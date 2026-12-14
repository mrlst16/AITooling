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

    /// <summary>
    /// Registers <see cref="IToolRunner"/>. Returns the HttpClient builder API tools are called
    /// with: set its base address to your API, and add a handler that sends the signed-in user's
    /// credentials.
    /// </summary>
    public static IHttpClientBuilder AddToolRunner(this IServiceCollection services)
    {
        services.TryAddScoped<IToolRunner, ToolRunner>();
        return services.AddHttpClient(ToolRunner.ApiClientName);
    }

    /// <summary>
    /// Registers <typeparamref name="TChatbot"/> as the app's <see cref="ChatbotBase"/>, for
    /// example <see cref="OpenAIChatbot"/>, with <typeparamref name="TToolProvider"/> supplying
    /// its tools. Call <see cref="AddToolRunner"/> too.
    /// </summary>
    public static IHttpClientBuilder AddChatbot<TChatbot, TToolProvider>(this IServiceCollection services, Action<ChatbotOptions> configure)
        where TChatbot : ChatbotBase
        where TToolProvider : class, IToolProvider
    {
        services.Configure(configure);
        services.TryAddScoped<IToolProvider, TToolProvider>();
        return services.AddHttpClient<ChatbotBase, TChatbot>();
    }

    /// <summary>
    /// Uses <typeparamref name="TFactory"/> to pick a handler for each place AITooling catches an
    /// exception. Optional.
    /// </summary>
    public static IServiceCollection AddAIToolingExceptionHandlerFactory<TFactory>(this IServiceCollection services)
        where TFactory : class, IAIToolingExceptionHandlerFactory =>
        services.Replace(ServiceDescriptor.Scoped<IAIToolingExceptionHandlerFactory, TFactory>());
}
