using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>
/// Turns tool definitions into the JSON one AI provider takes. Implement it for a provider the
/// package has no formatter for; <see cref="ToolDefinition.ToJsonSchema"/> gives the arguments.
/// </summary>
public interface IToolFormatter
{
    /// <summary>The value for the <c>tools</c> field of the provider's request.</summary>
    JsonArray Format(IEnumerable<ToolDefinition> tools);
}
