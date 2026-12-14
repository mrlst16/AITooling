using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AITooling;

/// <summary>
/// Google's Gemini API. Each tool call's whole part (with any thought signature) is kept in
/// <see cref="ToolCall.ProviderData"/> and sent back unchanged, as Gemini requires.
/// </summary>
public class GeminiChatbot(
    HttpClient http,
    IToolProvider toolProvider,
    IToolRunner tools,
    IOptions<ChatbotOptions> options,
    IAIToolingExceptionHandlerFactory? exceptionHandlers = null)
    : ChatbotBase(http, toolProvider, tools, options, exceptionHandlers)
{
    protected override string Endpoint =>
        $"{(Options.BaseUrl ?? "https://generativelanguage.googleapis.com/v1beta/").TrimEnd('/')}/models/{Options.Model}:generateContent";

    protected override void Authorize(HttpRequestMessage request) =>
        request.Headers.Add("x-goog-api-key", Options.ApiKey);

    /// <summary>
    /// Every tool in one <c>functionDeclarations</c> entry. <c>parametersJsonSchema</c> takes plain
    /// JSON Schema, which the older <c>parameters</c> field does not fully accept.
    /// </summary>
    protected override JsonNode FormatTools(IReadOnlyList<ToolDefinition> tools) => new JsonArray(
        new JsonObject
        {
            ["functionDeclarations"] = new JsonArray(
            [
                .. tools.Select(tool => new JsonObject
                {
                    ["name"] = tool.Name,
                    ["description"] = tool.Description,
                    ["parametersJsonSchema"] = tool.ToJsonSchema()
                })
            ])
        });

    protected override JsonObject BuildRequest(string? instructions, IReadOnlyList<ChatMessage> messages, JsonNode? tools)
    {
        var contents = new JsonArray();
        foreach (var message in messages)
        {
            switch (message.Role)
            {
                case ChatRole.User:
                    contents.Add(new JsonObject { ["role"] = "user", ["parts"] = new JsonArray(new JsonObject { ["text"] = message.Text }) });
                    break;
                case ChatRole.Tool:
                    // Results in a row share one user turn.
                    var part = new JsonObject
                    {
                        ["functionResponse"] = new JsonObject
                        {
                            ["name"] = message.ToolName,
                            ["response"] = new JsonObject { ["result"] = ResultOf(message.Text) }
                        }
                    };
                    if (contents.LastOrDefault() is JsonObject { } last && last["parts"]!.AsArray().Any(p => p!["functionResponse"] is not null))
                    {
                        last["parts"]!.AsArray().Add(part);
                    }
                    else
                    {
                        contents.Add(new JsonObject { ["role"] = "user", ["parts"] = new JsonArray(part) });
                    }

                    break;
                default:
                    contents.Add(Model(message));
                    break;
            }
        }

        var body = new JsonObject
        {
            ["contents"] = contents,
            ["generationConfig"] = new JsonObject { ["maxOutputTokens"] = Options.MaxTokens }
        };
        if (instructions is not null)
        {
            body["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = instructions }) };
        }

        if (tools is not null)
        {
            body["tools"] = tools;
        }

        return body;
    }

    protected override ModelTurn ParseResponse(JsonObject response)
    {
        var candidate = response["candidates"]?[0];
        var parts = candidate?["content"]?["parts"]?.AsArray() ?? [];
        var text = string.Concat(parts.Select(p => p!["text"]?.GetValue<string>()).OfType<string>());
        var calls = parts
            .Where(p => p!["functionCall"] is not null)
            .Select(p => new ToolCall(
                p!["functionCall"]!["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString("N"),
                p["functionCall"]!["name"]!.GetValue<string>(),
                p["functionCall"]!["args"]?.DeepClone().AsObject() ?? [],
                p.DeepClone()))
            .ToList();

        // No candidate at all means the prompt itself was blocked (promptFeedback.blockReason).
        var complete = candidate is not null
            && candidate["finishReason"]?.GetValue<string>() is null or "STOP" or "FINISH_REASON_UNSPECIFIED";

        return new ModelTurn(text.Length > 0 ? text : null, calls, complete);
    }

    private static JsonObject Model(ChatMessage message)
    {
        var parts = new JsonArray();
        if (!string.IsNullOrEmpty(message.Text))
        {
            parts.Add(new JsonObject { ["text"] = message.Text });
        }

        foreach (var call in message.ToolCalls ?? [])
        {
            parts.Add(call.ProviderData?.DeepClone()
                ?? new JsonObject { ["functionCall"] = new JsonObject { ["name"] = call.Name, ["args"] = call.Arguments.DeepClone() } });
        }

        return new JsonObject { ["role"] = "model", ["parts"] = parts };
    }

    /// <summary>A tool's JSON result as JSON, anything else as text.</summary>
    private static JsonNode? ResultOf(string? text)
    {
        if (text is null)
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text);
        }
        catch (System.Text.Json.JsonException)
        {
            return text;
        }
    }
}
