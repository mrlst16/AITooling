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
/// through the API explorer, and the <see cref="ITool"/> classes it registered. A service without
/// MVC, such as a worker, still publishes its registered tools.
/// </summary>
internal sealed class ToolScanService(
    IServiceProvider services,
    ILogger<ToolScanService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ToolDefinition> definitions;
        try
        {
            definitions = Scan();
        }
        catch (Exception exception)
        {
            // A scan failure is a mistake in the code: let it stop the service.
            await NotifyAsync(ExceptionSource.ToolScan, exception, cancellationToken);
            throw;
        }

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
            await NotifyAsync(ExceptionSource.DefinitionWrite, exception, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private List<ToolDefinition> Scan()
    {
        var serializerOptions = services.GetService<IOptions<JsonOptions>>()?.Value.JsonSerializerOptions
            ?? JsonSerializerOptions.Web;

        IReadOnlyList<ToolDefinition> apiTools = services.GetService<IApiDescriptionGroupCollectionProvider>() is { } apiExplorer
            ? new ApiToolScanner(apiExplorer, serializerOptions).Scan()
            : [];
        var localTools = new LocalToolScanner(services.GetServices<RegisteredTool>(), serializerOptions).Scan();

        List<ToolDefinition> definitions = [.. apiTools, .. localTools];
        EnsureUniqueNames(definitions);
        return definitions;
    }

    private async Task NotifyAsync(ExceptionSource source, Exception exception, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        if (scope.ServiceProvider.GetService<IAIToolingExceptionHandlerFactory>()?.For(source) is { } handler)
        {
            await handler.HandleAsync(exception, cancellationToken);
        }
    }

    /// <exception cref="InvalidOperationException">Two tools share a name.</exception>
    private static void EnsureUniqueNames(IEnumerable<ToolDefinition> definitions)
    {
        var duplicate = definitions.GroupBy(d => d.Name).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"The tool name \"{duplicate.Key}\" is used by more than one tool: {string.Join(", ", duplicate.Select(Describe))}.");
        }
    }

    private static string Describe(ToolDefinition definition) => definition switch
    {
        ApiToolDefinition api => $"{api.HttpMethod} {api.Route}",
        LocalToolDefinition => "a registered ITool class",
        _ => definition.Name
    };
}
