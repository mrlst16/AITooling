namespace AITooling;

/// <summary>
/// Picks the handler for each place AITooling catches an exception. Return the same handler for
/// every source to handle them all one way, or null for a source to leave it unhandled.
/// Optional: register one with
/// <see cref="ServiceCollectionExtensions.AddAIToolingExceptionHandlerFactory{TFactory}"/>.
/// </summary>
public interface IAIToolingExceptionHandlerFactory
{
    IAIToolingExceptionHandler? For(ExceptionSource source);
}
