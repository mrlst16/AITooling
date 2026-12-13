using System.Text.Json.Nodes;

namespace AITooling;

/// <param name="Name">The name the model uses for the argument.</param>
/// <param name="Schema">The JSON schema of the value, as the app's own JSON settings read it.</param>
public record ToolParameter(string Name, bool IsRequired, JsonNode Schema);
