namespace AITooling;

/// <summary>What one call to the model returned: text, tool calls, or both.</summary>
/// <param name="Complete">
/// False when the reply was cut off (token limit, context window) or refused or blocked.
/// </param>
public record ModelTurn(string? Text, IReadOnlyList<ToolCall> ToolCalls, bool Complete);
