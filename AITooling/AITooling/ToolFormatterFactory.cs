namespace AITooling;

public static class ToolFormatterFactory
{
    /// <summary>The formatter for <paramref name="provider"/>.</summary>
    public static IToolFormatter For(AIProvider provider) => provider switch
    {
        AIProvider.OpenAI => new OpenAIToolFormatter(),
        AIProvider.Claude => new ClaudeToolFormatter(),
        AIProvider.Gemini => new GeminiToolFormatter(),
        _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "No tool formatter for this provider.")
    };
}
