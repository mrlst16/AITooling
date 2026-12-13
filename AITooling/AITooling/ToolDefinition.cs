using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AITooling;

/// <summary>
/// A method published as a tool: a controller action (<see cref="ApiToolDefinition"/>) or any
/// other method (<see cref="MethodToolDefinition"/>). Serializes with a <c>kind</c> of
/// <c>api</c> or <c>method</c>, so an app can store it as one JSON value and read it back.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ApiToolDefinition), "api")]
[JsonDerivedType(typeof(MethodToolDefinition), "method")]
public abstract record ToolDefinition(string Name, string Description)
{
    /// <summary>The tool's arguments.</summary>
    public abstract IReadOnlyList<ToolParameter> Arguments { get; }

    /// <summary>
    /// The arguments as one JSON schema object, the form AI providers take for a tool's
    /// arguments: one property per argument.
    /// </summary>
    public JsonObject ToJsonSchema()
    {
        var properties = new JsonObject();
        var required = new JsonArray();
        foreach (var argument in Arguments)
        {
            properties[argument.Name] = argument.Schema.DeepClone();
            if (argument.IsRequired)
            {
                required.Add(argument.Name);
            }
        }

        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = required,
            ["additionalProperties"] = false
        };
    }
}
