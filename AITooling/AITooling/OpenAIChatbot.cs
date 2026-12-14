using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AITooling;

/// <summary>OpenAI's Chat Completions API.</summary>
public class OpenAIChatbot(
    HttpClient http,
    IToolProvider toolProvider,
    IToolRunner tools,
    IOptions<ChatbotOptions> options,
    IAIToolingExceptionHandlerFactory? exceptionHandlers = null)
    : ChatbotBase(http, toolProvider, tools, options, exceptionHandlers)
{
    protected override string Endpoint => (Options.BaseUrl ?? "https://api.openai.com/v1/").TrimEnd('/') + "/chat/completions";

    protected override void Authorize(HttpRequestMessage request) =>
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.ApiKey);

    protected override JsonNode FormatTools(IReadOnlyList<ToolDefinition> tools) => new JsonArray(
    [
        .. tools.Select(tool => new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["parameters"] = tool.ToJsonSchema()
            }
        })
    ]);

    protected override JsonObject BuildRequest(string? instructions, IReadOnlyList<ChatMessage> messages, JsonNode? tools)
    {
        var formatted = new JsonArray();
        if (instructions is not null)
        {
            formatted.Add(new JsonObject { ["role"] = "system", ["content"] = instructions });
        }

        foreach (var message in messages)
        {
            formatted.Add(message.Role switch
            {
                ChatRole.User => new JsonObject { ["role"] = "user", ["content"] = message.Text },
                ChatRole.Tool => new JsonObject { ["role"] = "tool", ["tool_call_id"] = message.ToolCallId, ["content"] = message.Text },
                _ => Assistant(message)
            });
        }

        var body = new JsonObject
        {
            ["model"] = Options.Model,
            ["messages"] = formatted,
            ["max_completion_tokens"] = Options.MaxTokens
        };
        if (tools is not null)
        {
            body["tools"] = tools;
        }

        return body;
    }

    protected override ModelTurn ParseResponse(JsonObject response)
    {
        var choice = response["choices"]![0]!;
        var message = choice["message"]!;
        var calls = message["tool_calls"]?.AsArray().Select(call => new ToolCall(
            call!["id"]!.GetValue<string>(),
            call["function"]!["name"]!.GetValue<string>(),
            JsonNode.Parse(call["function"]!["arguments"]!.GetValue<string>())?.AsObject() ?? [])).ToList();

        var refusal = message["refusal"]?.GetValue<string>();
        var complete = refusal is null && choice["finish_reason"]?.GetValue<string>() is not ("length" or "content_filter");

        return new ModelTurn(message["content"]?.GetValue<string>() ?? refusal, calls ?? [], complete);
    }

    private static JsonObject Assistant(ChatMessage message)
    {
        var formatted = new JsonObject { ["role"] = "assistant", ["content"] = message.Text };
        if (message.ToolCalls is { Count: > 0 } calls)
        {
            formatted["tool_calls"] = new JsonArray(
            [
                .. calls.Select(call => new JsonObject
                {
                    ["id"] = call.Id,
                    ["type"] = "function",
                    ["function"] = new JsonObject { ["name"] = call.Name, ["arguments"] = call.Arguments.ToJsonString() }
                })
            ]);
        }

        return formatted;
    }
}
