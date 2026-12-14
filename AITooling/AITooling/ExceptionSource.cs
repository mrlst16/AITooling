namespace AITooling;

/// <summary>Where in AITooling an exception was caught.</summary>
public enum ExceptionSource
{
    /// <summary>A tool threw while running. The model reads back the message.</summary>
    ToolCall,

    /// <summary>The request to the AI provider failed. The exception is rethrown.</summary>
    ModelCall,

    /// <summary>The startup scan failed. The exception is rethrown, which stops the service.</summary>
    ToolScan,

    /// <summary>The writer failed to save the definitions. The service keeps running.</summary>
    DefinitionWrite
}
