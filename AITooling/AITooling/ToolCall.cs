using System.Text.Json.Nodes;

namespace AITooling;

/// <summary>A tool the model asked to run.</summary>
/// <param name="Id">The provider's id for the call, used to match its result.</param>
/// <param name="Arguments">The arguments the model sent, keyed by argument name.</param>
/// <param name="ProviderData">
/// Anything the provider needs echoed back with the call on the next request, such as
/// Gemini's thought signature. Store it with the call and pass it back unchanged.
/// </param>
public record ToolCall(string Id, string Name, JsonObject Arguments, JsonNode? ProviderData = null);
