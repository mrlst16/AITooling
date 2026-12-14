namespace AITooling;

/// <summary>One message in a conversation.</summary>
/// <param name="Text">What was said; for a tool message, the tool's result.</param>
/// <param name="ToolCalls">On an assistant message, the tools it asked to run.</param>
/// <param name="ToolCallId">On a tool message, the call it answers.</param>
/// <param name="ToolName">On a tool message, the tool that ran.</param>
public record ChatMessage(
    ChatRole Role,
    string? Text,
    IReadOnlyList<ToolCall>? ToolCalls = null,
    string? ToolCallId = null,
    string? ToolName = null)
{
    public static ChatMessage FromUser(string text) => new(ChatRole.User, text);
}
