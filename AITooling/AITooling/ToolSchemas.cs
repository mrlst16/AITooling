using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace AITooling;

/// <summary>Builds argument schemas with the app's JSON settings.</summary>
internal static class ToolSchemas
{
    private static readonly JsonSchemaExporterOptions ExporterOptions = new() { TreatNullObliviousAsNonNullable = true };

    /// <summary>
    /// A read-only copy of the app's settings that the schema exporter can use. The app may also
    /// read numbers sent as strings; the model is only told about numbers.
    /// </summary>
    public static JsonSerializerOptions ReadOnlyCopy(JsonSerializerOptions source)
    {
        var copy = new JsonSerializerOptions(source)
        {
            TypeInfoResolver = source.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver(),
            NumberHandling = JsonNumberHandling.Strict
        };
        copy.MakeReadOnly();
        return copy;
    }

    public static JsonNode SchemaOf(this JsonSerializerOptions options, Type type) =>
        options.GetJsonSchemaAsNode(type, ExporterOptions);
}
