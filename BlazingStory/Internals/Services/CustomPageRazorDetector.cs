using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using BlazingStory.Internals.Models;
using BlazingStory.Types;

namespace BlazingStory.Internals.Services;

/// <summary>
/// This class detects types of custom Razor component and its <see cref="CustomPageAttribute"/> from assemblies.
/// </summary>
internal static class CustomPageRazorDetector
{
    /// <summary>
    /// Gets a type of Stories custom component and its <see cref="CustomPageAttribute"/> from assemblies.
    /// </summary>
    /// <param name="assemblies">Assemblies to detect types of custom Razor component.</param>
    [UnconditionalSuppressMessage("Trimming", "IL2026")]
    internal static IEnumerable<CustomPageRazorDescriptor> Detect(IEnumerable<Assembly>? assemblies)
    {
#pragma warning disable IL2067, IL2072, IL2077
        return [..
            from assembly in assemblies ?? []
            from type in assembly.GetTypes()
            let attribute = type.GetCustomAttribute<CustomPageAttribute>()
            where attribute is not null
            select new CustomPageRazorDescriptor(type, attribute)];
#pragma warning restore IL2067, IL2072, IL2077
    }

    /// <summary>
    /// Detects types of custom page Razor component and its <see cref="CustomPageAttribute"/> from assemblies and register them to the provided store.
    /// </summary>
    /// <param name="assemblies"></param>
    /// <param name="store"></param>
    public static void DetectAndRegisterToStore(IEnumerable<Assembly>? assemblies, CustomPageStore store)
    {
        foreach (var descriptor in Detect(assemblies)) store.RegisterCustomPageContainer(new(descriptor));
    }
}
