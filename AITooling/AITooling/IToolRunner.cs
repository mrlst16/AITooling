using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>Runs a tool the model called and returns what the model reads back.</summary>
public interface IToolRunner
{
    /// <summary>
    /// Whether this service can run the tool. A local tool runs only where its class is
    /// registered, so the chatbot leaves out the rest.
    /// </summary>
    bool CanRun(ToolDefinition tool);

    Task<string> RunAsync(ToolDefinition tool, JsonObject arguments, CancellationToken cancellationToken);
}
