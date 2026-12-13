using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AITooling;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Publishes the service's <see cref="AIToolAttribute"/> actions through
    /// <typeparamref name="TWriter"/> each time it starts. Call it in every service that marks
    /// tools: the attribute throws if it was never called. Calling it more than once is harmless.
    /// </summary>
    public static IServiceCollection AddAITools<TWriter>(this IServiceCollection services)
        where TWriter : class, IToolDefinitionWriter
    {
        AIToolingRegistration.IsRegistered = true;
        services.TryAddScoped<IToolDefinitionWriter, TWriter>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<Microsoft.Extensions.Hosting.IHostedService, ToolScanService>());
        return services;
    }
}
