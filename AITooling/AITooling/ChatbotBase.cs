using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AITooling;

/// <summary>
/// A conversation turn with tools, the same for every provider: call the model; if it asks for
/// tools, run the ones it was offered, send back their results and call it again; stop when it
/// answers. Each provider fills in how its requests and replies are shaped.
/// </summary>
public abstract class ChatbotBase(
    HttpClient http,
    IToolProvider toolProvider,
    IToolRunner tools,
    IOptions<ChatbotOptions> options,
    IAIToolingExceptionHandlerFactory? exceptionHandlers = null)
{
    protected ChatbotOptions Options => options.Value;

    public async Task<ChatResult> SendAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        var conversation = new List<ChatMessage>(request.Messages);
        var added = new List<ChatMessage>();
        var available = (await toolProvider.GetToolsAsync(cancellationToken)).Where(tools.CanRun).ToList();

        for (var round = 0; ; round++)
        {
            // Out of rounds: ask once more with no tools, so the model has to answer.
            var offered = round < Options.MaxToolRounds ? available : [];
            ModelTurn turn;
            try
            {
                turn = await CompleteAsync(request.Instructions, conversation, offered, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await NotifyAsync(ExceptionSource.ModelCall, exception, cancellationToken);
                throw;
            }


            var message = new ChatMessage(ChatRole.Assistant, turn.Text, turn.ToolCalls.Count > 0 ? turn.ToolCalls : null);
            conversation.Add(message);
            added.Add(message);
            // A cut-off or blocked reply ends the turn: its tool calls may be incomplete.
            if (turn.ToolCalls.Count == 0 || !turn.Complete)
            {
                return new ChatResult(message, added, turn.Complete);
            }

            foreach (var call in turn.ToolCalls)
            {
                var result = new ChatMessage(
                    ChatRole.Tool, await RunAsync(call, offered, cancellationToken), ToolCallId: call.Id, ToolName: call.Name);
                conversation.Add(result);
                added.Add(result);
            }
        }
    }

    /// <summary>One call to the model: shape the request, send it, read the reply.</summary>
    protected virtual async Task<ModelTurn> CompleteAsync(
        string? instructions, IReadOnlyList<ChatMessage> messages, IReadOnlyList<ToolDefinition> offered, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = JsonContent(BuildRequest(instructions, messages, offered.Count > 0 ? FormatTools(offered) : null))
        };
        Authorize(request);

        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"{GetType().Name} got {(int)response.StatusCode}: {body}", null, response.StatusCode);
        }

        return ParseResponse(JsonNode.Parse(body)!.AsObject());
    }

    /// <summary>The address requests go to, absolute or relative to the HttpClient's base address.</summary>
    protected abstract string Endpoint { get; }

    /// <summary>Adds the provider's credentials and any headers it requires.</summary>
    protected abstract void Authorize(HttpRequestMessage request);

    /// <summary>The value of the provider's <c>tools</c> field. <see cref="ToolDefinition.ToJsonSchema"/> gives each tool's arguments.</summary>
    protected abstract JsonNode FormatTools(IReadOnlyList<ToolDefinition> tools);

    /// <summary>The whole request body.</summary>
    protected abstract JsonObject BuildRequest(string? instructions, IReadOnlyList<ChatMessage> messages, JsonNode? tools);

    /// <summary>The text and tool calls in the provider's reply, and whether it finished.</summary>
    protected abstract ModelTurn ParseResponse(JsonObject response);

    /// <summary>
    /// Runs one call, only if its tool was offered: a model can name a tool it was never given.
    /// When a tool throws, its <see cref="IAIToolingExceptionHandler"/> (if any) is told, then the
    /// model reads back the message, so it can try something else.
    /// </summary>
    private async Task<string> RunAsync(ToolCall call, IReadOnlyList<ToolDefinition> offered, CancellationToken cancellationToken)
    {
        if (offered.FirstOrDefault(t => t.Name == call.Name) is not { } tool)
        {
            return $"Error: no tool named \"{call.Name}\" is available.";
        }

        try
        {
            return await tools.RunAsync(tool, call.Arguments, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await NotifyAsync(ExceptionSource.ToolCall, exception, cancellationToken);
            return $"Error: {exception.Message}";
        }
    }

    private Task NotifyAsync(ExceptionSource source, Exception exception, CancellationToken cancellationToken) =>
        exceptionHandlers?.For(source)?.HandleAsync(exception, cancellationToken) ?? Task.CompletedTask;

    private static StringContent JsonContent(JsonObject body) =>
        new(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
}
