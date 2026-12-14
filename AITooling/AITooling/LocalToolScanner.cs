using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>
/// Describes the <see cref="ITool"/> classes this service registered. A
/// <see cref="Tool{TArguments}"/> takes the properties of its arguments type; any other
/// <see cref="ITool"/> takes none.
/// </summary>
internal class LocalToolScanner(IEnumerable<RegisteredTool> tools, JsonSerializerOptions serializerOptions)
{
    private readonly JsonSerializerOptions options = ToolSchemas.ReadOnlyCopy(serializerOptions);

    public IReadOnlyList<LocalToolDefinition> Scan() =>
    [
        .. tools.Select(t => new LocalToolDefinition(t.Tool.Name, t.Tool.Description, [.. ParametersOf(t.Type)]))
    ];

    private IEnumerable<ToolParameter> ParametersOf(Type toolType)
    {
        if (ArgumentsTypeOf(toolType) is not { } argumentsType)
        {
            yield break;
        }

        var schema = options.SchemaOf(argumentsType).AsObject();
        var required = new HashSet<string>(
            schema["required"]?.AsArray().Select(n => n!.GetValue<string>()) ?? [], StringComparer.OrdinalIgnoreCase);

        // A record's constructor parameters without defaults are required too.
        var constructor = argumentsType.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault();
        foreach (var parameter in constructor?.GetParameters() ?? [])
        {
            if (!parameter.HasDefaultValue && parameter.Name is not null)
            {
                required.Add(parameter.Name);
            }
        }

        foreach (var (name, propertySchema) in schema["properties"]?.AsObject() ?? new JsonObject())
        {
            yield return new ToolParameter(name, required.Contains(name), propertySchema!.DeepClone());
        }
    }

    private static Type? ArgumentsTypeOf(Type toolType)
    {
        for (var type = toolType; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Tool<>))
            {
                return type.GetGenericArguments()[0];
            }
        }

        return null;
    }
}
