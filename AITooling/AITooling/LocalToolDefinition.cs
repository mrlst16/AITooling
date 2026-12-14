using System.Text.Json.Serialization;

namespace AITooling;

/// <summary>
/// An <see cref="ITool"/> class published as a tool. It runs only in a service that registered it
/// with <see cref="ServiceCollectionExtensions.AddTool{TTool}"/>.
/// </summary>
public record LocalToolDefinition(string Name, string Description, IReadOnlyList<ToolParameter> Parameters)
    : ToolDefinition(Name, Description)
{
    [JsonIgnore]
    public override IReadOnlyList<ToolParameter> Arguments => Parameters;
}
