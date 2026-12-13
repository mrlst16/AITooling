using System.Reflection;
using System.Text.Json;

namespace AITooling;

/// <summary>
/// Finds <see cref="AIToolAttribute"/> methods on any class in the given assemblies, public or
/// not, instance or static. Controller actions are left to <see cref="ApiToolScanner"/>.
/// </summary>
public class MethodToolScanner(IEnumerable<Assembly> assemblies, JsonSerializerOptions serializerOptions)
{
    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private readonly JsonSerializerOptions options = ToolSchemas.ReadOnlyCopy(serializerOptions);

    /// <param name="skip">Methods already published another way, such as controller actions.</param>
    public IReadOnlyList<MethodToolDefinition> Scan(IEnumerable<MethodInfo>? skip = null)
    {
        var skipped = new HashSet<MethodInfo>(skip ?? []);
        var definitions = new List<MethodToolDefinition>();
        foreach (var type in assemblies.Distinct().SelectMany(TypesOf))
        {
            foreach (var method in type.GetMethods(AllDeclared))
            {
                if (skipped.Contains(method) || method.GetCustomAttribute<AIToolAttribute>() is not { } tool)
                {
                    continue;
                }

                definitions.Add(new MethodToolDefinition(
                    tool.Name,
                    tool.Description,
                    type.AssemblyQualifiedName ?? type.FullName ?? type.Name,
                    method.Name,
                    method.IsStatic,
                    [.. ParametersOf(method)]));
            }
        }

        return definitions;
    }

    private IEnumerable<ToolParameter> ParametersOf(MethodInfo method)
    {
        foreach (var parameter in method.GetParameters())
        {
            // The caller supplies the cancellation token, never the model.
            if (parameter.ParameterType == typeof(CancellationToken) || parameter.Name is null)
            {
                continue;
            }

            yield return new ToolParameter(
                JsonNamingPolicy.CamelCase.ConvertName(parameter.Name),
                !parameter.HasDefaultValue,
                options.SchemaOf(parameter.ParameterType));
        }
    }

    private static IEnumerable<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}
