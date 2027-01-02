using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using BlazingStory.Abstractions;
using BlazingStory.Types;

namespace BlazingStory.Internals.Services;

/// <summary>
/// This class detects types of Stories Razor component (..stories.razor) and its <see cref="StoriesAttribute"/> from assemblies.
/// </summary>
internal static class StoriesRazorDetector
{
    /// <summary>
    /// Gets a type of Stories Razor component (..stories.razor) and its <see cref="StoriesAttribute"/> from assemblies.
    /// </summary>
    /// <param name="assemblies">Assemblies to detect types of Stories Razor component (..stories.razor).</param>
    [UnconditionalSuppressMessage("Trimming", "IL2026")]
    internal static IEnumerable<StoriesRazorDescriptor> Detect(IEnumerable<Assembly>? assemblies)
    {
#pragma warning disable IL2067, IL2072, IL2077
        return [..
            from assembly in assemblies ?? []
            from type in assembly.GetTypes()
            let attribute = type.GetCustomAttribute<StoriesAttribute>()
            where attribute is not null
            select new StoriesRazorDescriptor(type, attribute)];
#pragma warning restore IL2067, IL2072, IL2077
    }
}
