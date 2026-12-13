namespace AITooling;

/// <summary>
/// Saves the tools a service publishes, wherever the app keeps them. Called once each time the
/// service starts, with every <see cref="AIToolAttribute"/> method it has; one it no longer has is
/// simply missing from the list.
/// </summary>
public interface IToolDefinitionWriter
{
    Task WriteAsync(IReadOnlyList<ToolDefinition> definitions, CancellationToken cancellationToken);
}
