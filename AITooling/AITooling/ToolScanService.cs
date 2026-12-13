using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AITooling;

/// <summary>
/// Scans the service when it starts and hands its tools to the app's writer: controller actions
/// through the API explorer, and every other marked method in the app's own assemblies. A service
/// without MVC, such as a worker, still publishes its method tools.
/// </summary>
internal sealed class ToolScanService(
    IServiceProvider services,
    IHostEnvironment environment,
    ILogger<ToolScanService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var serializerOptions = services.GetService<IOptions<JsonOptions>>()?.Value.JsonSerializerOptions
            ?? JsonSerializerOptions.Web;

        var apiScanner = services.GetService<IApiDescriptionGroupCollectionProvider>() is { } apiExplorer
            ? new ApiToolScanner(apiExplorer, serializerOptions)
            : null;
        IReadOnlyList<ToolDefinition> apiTools = apiScanner?.Scan() ?? [];

        var root = Assembly.Load(new AssemblyName(environment.ApplicationName));
        var methodTools = new MethodToolScanner(ToolAssemblies.From(root), serializerOptions)
            .Scan(apiScanner?.ActionMethods);

        // A duplicate name is a mistake in the code: let it stop the service.
        List<ToolDefinition> definitions = [.. apiTools, .. methodTools];
        EnsureUniqueNames(definitions);

        try
        {
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IToolDefinitionWriter>().WriteAsync(definitions, cancellationToken);
            logger.LogInformation("Published {Count} AI tools", definitions.Count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The service still runs; its tools keep their last written definitions.
            logger.LogError(exception, "Could not write the {Count} AI tool definitions", definitions.Count);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <exception cref="InvalidOperationException">Two tools share a name.</exception>
    private static void EnsureUniqueNames(IEnumerable<ToolDefinition> definitions)
    {
        var duplicate = definitions.GroupBy(d => d.Name).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"The tool name \"{duplicate.Key}\" is used by more than one method: {string.Join(", ", duplicate.Select(Describe))}.");
        }
    }

    private static string Describe(ToolDefinition definition) => definition switch
    {
        ApiToolDefinition api => $"{api.HttpMethod} {api.Route}",
        MethodToolDefinition method => $"{method.TypeName.Split(',')[0]}.{method.MethodName}",
        _ => definition.Name
    };
}
