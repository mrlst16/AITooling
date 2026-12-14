namespace AITooling;

/// <param name="Messages">The conversation so far, ending with the user's new message.</param>
/// <param name="Instructions">The system prompt, if any.</param>
public record ChatRequest(IReadOnlyList<ChatMessage> Messages, string? Instructions = null);
