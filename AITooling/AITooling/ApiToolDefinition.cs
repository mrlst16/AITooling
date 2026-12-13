using System.Text.Json.Serialization;

namespace AITooling;

/// <summary>A controller action published as a tool. Call it over HTTP.</summary>
/// <param name="HttpMethod">GET, POST and so on.</param>
/// <param name="Route">The route template without constraints, for example <c>jobs/{id}</c>.</param>
public record ApiToolDefinition(
    string Name,
    string Description,
    string HttpMethod,
    string Route,
    IReadOnlyList<ApiToolParameter> Parameters) : ToolDefinition(Name, Description)
{
    [JsonIgnore]
    public override IReadOnlyList<ToolParameter> Arguments => Parameters;
}
