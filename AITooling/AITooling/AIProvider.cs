namespace AITooling;

/// <summary>The AI providers <see cref="ToolFormatterFactory"/> has a formatter for.</summary>
public enum AIProvider
{
    /// <summary>OpenAI's Chat Completions API.</summary>
    OpenAI,

    /// <summary>Anthropic's Messages API.</summary>
    Claude,

    /// <summary>Google's Gemini API.</summary>
    Gemini
}
