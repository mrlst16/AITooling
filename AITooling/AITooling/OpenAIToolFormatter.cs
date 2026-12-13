using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>
/// OpenAI's Chat Completions: <c>{ "type": "function", "function": { "name", "description", "parameters" } }</c>
/// per tool.
/// </summary>
public class OpenAIToolFormatter : IToolFormatter
{
    public JsonArray Format(IEnumerable<ToolDefinition> tools) =>
    [
        .. tools.Select(tool => new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = tool.Name,
                ["description"] = tool.Description,
                ["parameters"] = tool.ToJsonSchema()
            }
        })
    ];
}
