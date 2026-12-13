using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>An argument of an API tool, with where it goes in the HTTP request.</summary>
public record ApiToolParameter(string Name, ParameterLocation Location, bool IsRequired, JsonNode Schema)
    : ToolParameter(Name, IsRequired, Schema);
