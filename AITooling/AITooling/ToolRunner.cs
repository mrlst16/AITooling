using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;

namespace AITooling;

/// <summary>
/// Runs API tools over HTTP with the <see cref="ApiClientName"/> client, and method tools in
/// process, taking an instance method's class from DI (or creating it with its dependencies).
/// </summary>
public partial class ToolRunner(IServiceProvider services, IHttpClientFactory httpClients) : IToolRunner
{
    /// <summary>
    /// The named HttpClient API tools are called with. Give it the base address of your API, and
    /// a handler that adds the signed-in user's credentials.
    /// </summary>
    public const string ApiClientName = "AITooling.Api";

    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    public Task<string> RunAsync(ToolDefinition tool, JsonObject arguments, CancellationToken cancellationToken) => tool switch
    {
        ApiToolDefinition api => CallApiAsync(api, arguments, cancellationToken),
        MethodToolDefinition method => InvokeMethodAsync(method, arguments, cancellationToken),
        _ => throw new NotSupportedException($"No way to run a {tool.GetType().Name}.")
    };

    private async Task<string> CallApiAsync(ApiToolDefinition tool, JsonObject arguments, CancellationToken cancellationToken)
    {
        var path = RouteParameter().Replace(tool.Route, match =>
            Uri.EscapeDataString(TextOf(arguments[match.Groups[1].Value])));

        var query = tool.Parameters
            .Where(p => p.Location == ParameterLocation.Query && arguments[p.Name] is not null)
            .Select(p => $"{Uri.EscapeDataString(p.Name)}={Uri.EscapeDataString(TextOf(arguments[p.Name]))}")
            .ToList();
        if (query.Count > 0)
        {
            path += "?" + string.Join("&", query);
        }

        using var request = new HttpRequestMessage(new HttpMethod(tool.HttpMethod), path);
        if (tool.Parameters.FirstOrDefault(p => p.Location == ParameterLocation.Body) is { } body)
        {
            request.Content = new StringContent(arguments[body.Name]?.ToJsonString() ?? "null", Encoding.UTF8, "application/json");
        }

        using var response = await httpClients.CreateClient(ApiClientName).SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return response.IsSuccessStatusCode ? content : $"Error {(int)response.StatusCode}: {content}";
    }

    private async Task<string> InvokeMethodAsync(MethodToolDefinition tool, JsonObject arguments, CancellationToken cancellationToken)
    {
        var type = Type.GetType(tool.TypeName, throwOnError: true)!;
        var method = type.GetMethods(AllDeclared)
            .Single(m => m.Name == tool.MethodName && m.GetCustomAttribute<AIToolAttribute>()?.Name == tool.Name);

        var values = method.GetParameters().Select(parameter =>
        {
            if (parameter.ParameterType == typeof(CancellationToken))
            {
                return cancellationToken;
            }

            var argument = arguments[JsonNamingPolicy.CamelCase.ConvertName(parameter.Name!)];
            if (argument is null)
            {
                return parameter.HasDefaultValue ? parameter.DefaultValue : null;
            }

            return argument.Deserialize(parameter.ParameterType, JsonSerializerOptions.Web);
        }).ToArray();

        using var scope = services.CreateScope();
        var instance = tool.IsStatic ? null : ActivatorUtilities.GetServiceOrCreateInstance(scope.ServiceProvider, type);

        object? result;
        try
        {
            result = method.Invoke(instance, values);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            throw exception.InnerException;
        }

        result = await UnwrapAsync(method.ReturnType, result);
        return result switch
        {
            null => "Done.",
            string text => text,
            _ => JsonSerializer.Serialize(result, JsonSerializerOptions.Web)
        };
    }

    /// <summary>Awaits a Task or ValueTask and returns its value, if it has one.</summary>
    private static async Task<object?> UnwrapAsync(Type returnType, object? result)
    {
        if (result is Task task)
        {
            await task;
            return returnType.IsGenericType ? returnType.GetProperty(nameof(Task<object>.Result))!.GetValue(task) : null;
        }

        if (returnType == typeof(ValueTask))
        {
            await (ValueTask)result!;
            return null;
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>))
        {
            var asTask = (Task)returnType.GetMethod(nameof(ValueTask<object>.AsTask))!.Invoke(result, null)!;
            await asTask;
            return asTask.GetType().GetProperty(nameof(Task<object>.Result))!.GetValue(asTask);
        }

        return result;
    }

    private static string TextOf(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : node?.ToJsonString() ?? string.Empty;

    [GeneratedRegex("{([^}]+)}")]
    private static partial Regex RouteParameter();
}
