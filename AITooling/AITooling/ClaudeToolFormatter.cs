using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>Anthropic's Messages API: <c>{ "name", "description", "input_schema" }</c> per tool.</summary>
public class ClaudeToolFormatter : IToolFormatter
{
    public JsonArray Format(IEnumerable<ToolDefinition> tools) =>
    [
        .. tools.Select(tool => new JsonObject
        {
            ["name"] = tool.Name,
            ["description"] = tool.Description,
            ["input_schema"] = tool.ToJsonSchema()
        })
    ];
}
