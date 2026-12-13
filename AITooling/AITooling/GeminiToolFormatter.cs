using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>
/// Google's Gemini API: every tool goes in one
/// <c>{ "functionDeclarations": [ { "name", "description", "parametersJsonSchema" } ] }</c>
/// entry. <c>parametersJsonSchema</c> takes plain JSON Schema, which the older
/// <c>parameters</c> field does not fully accept.
/// </summary>
public class GeminiToolFormatter : IToolFormatter
{
    public JsonArray Format(IEnumerable<ToolDefinition> tools) =>
    [
        new JsonObject
        {
            ["functionDeclarations"] = new JsonArray(
            [
                .. tools.Select(tool => new JsonObject
                {
                    ["name"] = tool.Name,
                    ["description"] = tool.Description,
                    ["parametersJsonSchema"] = tool.ToJsonSchema()
                })
            ])
        }
    ];
}
