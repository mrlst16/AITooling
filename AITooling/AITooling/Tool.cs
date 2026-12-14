using System.Text.Json;
using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>
/// A tool whose arguments are the properties of <typeparamref name="TArguments"/>. The model is
/// given their schema, and its arguments are read into a <typeparamref name="TArguments"/>.
/// </summary>
public abstract class Tool<TArguments> : ITool
    where TArguments : class
{
    public Task<string> RunAsync(JsonObject arguments, CancellationToken cancellationToken) =>
        RunAsync(arguments.Deserialize<TArguments>(JsonSerializerOptions.Web)!, cancellationToken);

    /// <returns>What the model reads back.</returns>
    protected abstract Task<string> RunAsync(TArguments arguments, CancellationToken cancellationToken);
}
