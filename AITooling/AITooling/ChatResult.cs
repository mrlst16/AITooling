namespace AITooling;

/// <param name="Reply">The assistant's last message.</param>
/// <param name="Added">
/// Every message this turn added, in order: assistant messages that called tools, the tool
/// results, and the reply. Save them to carry the conversation on.
/// </param>
/// <param name="Complete">
/// False when the reply was cut off, refused or blocked, so its text may be partial or missing.
/// Tell the user when it is false.
/// </param>
public record ChatResult(ChatMessage Reply, IReadOnlyList<ChatMessage> Added, bool Complete);
