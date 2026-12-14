using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>Runs a tool the model called and returns what the model reads back.</summary>
public interface IToolRunner
{
    Task<string> RunAsync(ToolDefinition tool, JsonObject arguments, CancellationToken cancellationToken);
}
