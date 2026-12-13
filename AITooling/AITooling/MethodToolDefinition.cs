using System.Text.Json.Serialization;

namespace AITooling;

/// <summary>
/// A method on any class published as a tool. Call it in process: resolve
/// <see cref="TypeName"/> (from DI, for an instance method) and invoke <see cref="MethodName"/>
/// with the model's arguments.
/// </summary>
/// <param name="TypeName">The declaring type's assembly-qualified name, as <c>Type.GetType</c> reads it.</param>
/// <param name="IsStatic">True when the method needs no instance.</param>
public record MethodToolDefinition(
    string Name,
    string Description,
    string TypeName,
    string MethodName,
    bool IsStatic,
    IReadOnlyList<ToolParameter> Parameters) : ToolDefinition(Name, Description)
{
    [JsonIgnore]
    public override IReadOnlyList<ToolParameter> Arguments => Parameters;
}
