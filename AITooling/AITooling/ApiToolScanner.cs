using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AITooling;

/// <summary>
/// Reads the running service's <see cref="AIToolAttribute"/> actions through ASP.NET's API
/// explorer, so it sees every controller the service registered, including those from other
/// assemblies it references.
/// </summary>
public class ApiToolScanner(IApiDescriptionGroupCollectionProvider apiExplorer, JsonSerializerOptions serializerOptions)
{
    private readonly JsonSerializerOptions options = ToolSchemas.ReadOnlyCopy(serializerOptions);

    /// <summary>The methods behind the actions this scanner publishes, so the method scan skips them.</summary>
    public IEnumerable<System.Reflection.MethodInfo> ActionMethods =>
        apiExplorer.ApiDescriptionGroups.Items.SelectMany(g => g.Items)
            .Select(a => a.ActionDescriptor)
            .OfType<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()
            .Select(a => a.MethodInfo);

    public IReadOnlyList<ApiToolDefinition> Scan()
    {
        var definitions = new List<ApiToolDefinition>();
        foreach (var api in apiExplorer.ApiDescriptionGroups.Items.SelectMany(g => g.Items))
        {
            if (api.ActionDescriptor.EndpointMetadata.OfType<AIToolAttribute>().FirstOrDefault() is not { } tool)
            {
                continue;
            }

            definitions.Add(new ApiToolDefinition(
                tool.Name,
                tool.Description,
                api.HttpMethod ?? "GET",
                api.RelativePath ?? string.Empty,
                [.. ParametersOf(api)]));
        }

        return definitions;
    }

    private IEnumerable<ApiToolParameter> ParametersOf(ApiDescription api)
    {
        foreach (var parameter in api.ParameterDescriptions)
        {
            ParameterLocation? location =
                parameter.Source == BindingSource.Path ? ParameterLocation.Path
                : parameter.Source == BindingSource.Query ? ParameterLocation.Query
                : parameter.Source == BindingSource.Body ? ParameterLocation.Body
                : null;

            // Services, headers, forms and the like are not something a model can supply.
            if (location is null || parameter.Type is null)
            {
                continue;
            }

            yield return new ApiToolParameter(
                parameter.Name,
                location.Value,
                location == ParameterLocation.Path || parameter.IsRequired,
                options.SchemaOf(parameter.Type));
        }
    }
}
