using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AITooling;

/// <summary>Anthropic's Messages API.</summary>
public class ClaudeChatbot(
    HttpClient http,
    IToolProvider toolProvider,
    IToolRunner tools,
    IOptions<ChatbotOptions> options,
    IAIToolingExceptionHandlerFactory? exceptionHandlers = null)
    : ChatbotBase(http, toolProvider, tools, options, exceptionHandlers)
{
    private const string ApiVersion = "2023-06-01";

    protected override string Endpoint => (Options.BaseUrl ?? "https://api.anthropic.com/v1/").TrimEnd('/') + "/messages";

    protected override void Authorize(HttpRequestMessage request)
    {
        request.Headers.Add("x-api-key", Options.ApiKey);
        request.Headers.Add("anthropic-version", ApiVersion);
    }

    protected override JsonNode FormatTools(IReadOnlyList<ToolDefinition> tools) => new JsonArray(
    [
        .. tools.Select(tool => new JsonObject
        {
            ["name"] = tool.Name,
            ["description"] = tool.Description,
            ["input_schema"] = tool.ToJsonSchema()
        })
    ]);

    protected override JsonObject BuildRequest(string? instructions, IReadOnlyList<ChatMessage> messages, JsonNode? tools)
    {
        var formatted = new JsonArray();
        foreach (var message in messages)
        {
            switch (message.Role)
            {
                case ChatRole.User:
                    formatted.Add(new JsonObject { ["role"] = "user", ["content"] = message.Text });
                    break;
                case ChatRole.Tool:
                    // Claude takes tool results as user content; results in a row share one message.
                    var result = new JsonObject { ["type"] = "tool_result", ["tool_use_id"] = message.ToolCallId, ["content"] = message.Text };
                    if (formatted.LastOrDefault() is JsonObject { } last && last["role"]?.GetValue<string>() == "user" && last["content"] is JsonArray results)
                    {
                        results.Add(result);
                    }
                    else
                    {
                        formatted.Add(new JsonObject { ["role"] = "user", ["content"] = new JsonArray(result) });
                    }

                    break;
                default:
                    formatted.Add(Assistant(message));
                    break;
            }
        }

        var body = new JsonObject
        {
            ["model"] = Options.Model,
            ["max_tokens"] = Options.MaxTokens,
            ["messages"] = formatted
        };
        if (instructions is not null)
        {
            body["system"] = instructions;
        }

        if (tools is not null)
        {
            body["tools"] = tools;
        }

        return body;
    }

    protected override ModelTurn ParseResponse(JsonObject response)
    {
        var blocks = response["content"]!.AsArray();
        var text = string.Concat(blocks
            .Where(b => b!["type"]!.GetValue<string>() == "text")
            .Select(b => b!["text"]!.GetValue<string>()));
        var calls = blocks
            .Where(b => b!["type"]!.GetValue<string>() == "tool_use")
            .Select(b => new ToolCall(
                b!["id"]!.GetValue<string>(),
                b["name"]!.GetValue<string>(),
                b["input"]?.DeepClone().AsObject() ?? []))
            .ToList();

        var complete = response["stop_reason"]?.GetValue<string>() is not ("max_tokens" or "model_context_window_exceeded" or "refusal");

        return new ModelTurn(text.Length > 0 ? text : null, calls, complete);
    }

    private static JsonObject Assistant(ChatMessage message)
    {
        var content = new JsonArray();
        if (!string.IsNullOrEmpty(message.Text))
        {
            content.Add(new JsonObject { ["type"] = "text", ["text"] = message.Text });
        }

        foreach (var call in message.ToolCalls ?? [])
        {
            content.Add(new JsonObject
            {
                ["type"] = "tool_use",
                ["id"] = call.Id,
                ["name"] = call.Name,
                ["input"] = call.Arguments.DeepClone()
            });
        }

        return new JsonObject { ["role"] = "assistant", ["content"] = content };
    }
}
