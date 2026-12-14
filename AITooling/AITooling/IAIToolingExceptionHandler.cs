namespace AITooling;

/// <summary>
/// Told about an exception AITooling caught. AITooling then carries on as it would without it.
/// <see cref="IAIToolingExceptionHandlerFactory"/> picks which handler hears about which exceptions.
/// </summary>
public interface IAIToolingExceptionHandler
{
    Task HandleAsync(Exception exception, CancellationToken cancellationToken);
}
