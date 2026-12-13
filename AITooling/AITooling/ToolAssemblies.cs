using System.Reflection;
using Microsoft.Extensions.DependencyModel;

namespace AITooling;

/// <summary>
/// The app's own assemblies: the one it starts from, every project in its dependency list, and
/// everything those reference, leaving out .NET and Microsoft's. The dependency list matters
/// because the compiler drops a reference to an assembly whose types the app never uses.
/// </summary>
internal static class ToolAssemblies
{
    private static readonly string[] FrameworkPrefixes = ["System", "Microsoft", "netstandard", "mscorlib", "WindowsBase"];

    public static IReadOnlyList<Assembly> From(Assembly root)
    {
        var found = new Dictionary<string, Assembly>();
        var pending = new Stack<Assembly>([root, .. ProjectsOf(root)]);
        while (pending.Count > 0)
        {
            var assembly = pending.Pop();
            if (assembly.GetName().Name is not { } name || found.ContainsKey(name))
            {
                continue;
            }

            found[name] = assembly;
            foreach (var reference in assembly.GetReferencedAssemblies())
            {
                if (reference.Name is null || found.ContainsKey(reference.Name) || IsFramework(reference.Name))
                {
                    continue;
                }

                try
                {
                    pending.Push(Assembly.Load(reference));
                }
                catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
                {
                    // A reference the app never loads has no tools it could run.
                }
            }
        }

        return [.. found.Values];
    }

    private static IEnumerable<Assembly> ProjectsOf(Assembly root)
    {
        var context = DependencyContext.Load(root) ?? DependencyContext.Default;
        foreach (var library in context?.RuntimeLibraries.Where(l => l.Type == "project") ?? [])
        {
            Assembly? assembly;
            try
            {
                assembly = Assembly.Load(new AssemblyName(library.Name));
            }
            catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
            {
                continue;
            }

            yield return assembly;
        }
    }

    private static bool IsFramework(string name) =>
        FrameworkPrefixes.Any(prefix => name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal));
}
