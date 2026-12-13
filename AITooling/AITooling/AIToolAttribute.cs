using System.Text.RegularExpressions;

namespace AITooling;

/// <summary>
/// Marks a method as a tool an AI model may call: a controller action, or a method on any other
/// class. When the app starts, its parameters (and, for an action, its verb and route) are read
/// and handed to the app's <see cref="IToolDefinitionWriter"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed partial class AIToolAttribute : Attribute
{
    /// <param name="name">
    /// The tool's name as the model sees it: letters, digits, underscores and hyphens, up to 64
    /// characters. Unique across everything the app publishes.
    /// </param>
    /// <param name="description">
    /// What the tool does, in words the model can act on. Used when the tool is first written; the
    /// app may keep its own copy after that.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// <c>AddAITools()</c> was never called, or the name is not one a model accepts.
    /// </exception>
    public AIToolAttribute(string name, string description)
    {
        if (!AIToolingRegistration.IsRegistered)
        {
            throw new InvalidOperationException(
                $"[AITool(\"{name}\")] is used, but AddAITools() was never called, so no tool definitions would be written.");
        }

        if (string.IsNullOrEmpty(name) || !ValidName().IsMatch(name))
        {
            throw new InvalidOperationException(
                $"\"{name}\" is not a valid tool name: use letters, digits, underscores and hyphens, up to 64 characters.");
        }

        Name = name;
        Description = description;
    }

    public string Name { get; }

    public string Description { get; }

    [GeneratedRegex("^[a-zA-Z0-9_-]{1,64}$")]
    private static partial Regex ValidName();
}
