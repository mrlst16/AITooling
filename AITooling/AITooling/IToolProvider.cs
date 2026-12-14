namespace AITooling;

/// <summary>
/// Supplies the tools the model may call on this turn, such as the ones the signed-in user has
/// permission to use. Only these can run.
/// </summary>
public interface IToolProvider
{
    Task<IReadOnlyList<ToolDefinition>> GetToolsAsync(CancellationToken cancellationToken);
}
