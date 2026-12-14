namespace AITooling;

/// <summary>Settings for a chatbot.</summary>
public class ChatbotOptions
{
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The provider's model name, such as <c>gpt-5.4-mini</c> or <c>claude-sonnet-5-5</c>.</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>The provider's API address; each chatbot has its own default.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>The most tokens the model may answer with. Claude requires it; others use it when set.</summary>
    public int MaxTokens { get; set; } = 1024;

    /// <summary>
    /// How many rounds of tool calls one turn may run. When it is reached, the model is asked once
    /// more without tools, so it has to answer.
    /// </summary>
    public int MaxToolRounds { get; set; } = 5;
}
