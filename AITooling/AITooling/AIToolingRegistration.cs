namespace AITooling;

/// <summary>
/// Set by <see cref="ServiceCollectionExtensions.AddAITools{TWriter}"/>. <see cref="AIToolAttribute"/>
/// checks it, so a service that marks tools but never registers the scan fails when ASP.NET first
/// reads its controllers instead of silently publishing nothing.
/// </summary>
internal static class AIToolingRegistration
{
    private static volatile bool isRegistered;

    internal static bool IsRegistered
    {
        get => isRegistered;
        set => isRegistered = value;
    }
}
