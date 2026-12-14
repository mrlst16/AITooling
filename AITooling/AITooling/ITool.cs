using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>
/// A tool that runs in the service that registers it, with
/// <see cref="ServiceCollectionExtensions.AddTool{TTool}"/>. Mark the class with
/// <see cref="AIToolAttribute"/>. Extend <see cref="Tool{TArguments}"/> to get typed arguments
/// and a schema for them; implement this directly for a tool that takes none.
/// </summary>
public interface ITool
{
    /// <returns>What the model reads back.</returns>
    Task<string> RunAsync(JsonObject arguments, CancellationToken cancellationToken);
}
