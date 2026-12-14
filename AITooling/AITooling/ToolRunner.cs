using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;

namespace AITooling;

/// <summary>
/// Runs API tools over HTTP with the <see cref="ApiClientName"/> client, and local tools by
/// taking the <see cref="ITool"/> registered under their name from DI.
/// </summary>
public partial class ToolRunner(IServiceProvider services, IHttpClientFactory httpClients) : IToolRunner
{
    /// <summary>
    /// The named HttpClient API tools are called with. Give it the base address of your API, and
    /// a handler that adds the signed-in user's credentials.
    /// </summary>
    public const string ApiClientName = "AITooling.Api";

    public bool CanRun(ToolDefinition tool) => tool switch
    {
        ApiToolDefinition => true,
        LocalToolDefinition local => services.GetService<IServiceProviderIsKeyedService>()?.IsKeyedService(typeof(ITool), local.Name) == true,
        _ => false
    };

    public Task<string> RunAsync(ToolDefinition tool, JsonObject arguments, CancellationToken cancellationToken) => tool switch
    {
        ApiToolDefinition api => CallApiAsync(api, arguments, cancellationToken),
        LocalToolDefinition local => services.GetRequiredKeyedService<ITool>(local.Name).RunAsync(arguments, cancellationToken),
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

    private static string TextOf(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : node?.ToJsonString() ?? string.Empty;

    [GeneratedRegex("{([^}]+)}")]
    private static partial Regex RouteParameter();
}
