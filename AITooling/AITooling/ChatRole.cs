namespace AITooling;

/// <summary>Who a message in a conversation is from.</summary>
public enum ChatRole
{
    User,
    Assistant,

    /// <summary>The result of a tool the assistant called.</summary>
    Tool
}
