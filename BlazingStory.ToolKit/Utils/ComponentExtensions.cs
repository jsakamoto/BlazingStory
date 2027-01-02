using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace BlazingStory.ToolKit.Utils;

/// <summary>
/// This class contains extension methods for the Razor Components.
/// </summary>
public static class ComponentExtensions
{
    private static readonly List<Namespace> PredefinedNamespaces =
    [
        // Predefined namespaces
        new Namespace("BlazingStory", ""),
        new Namespace("BlazingStory", "Components"),

        new Namespace("BlazingStory.ToolKit", "Buttons", true),
        new Namespace("BlazingStory.ToolKit", "Icons", true),
        new Namespace("BlazingStory.ToolKit", "Inputs", true),
        new Namespace("BlazingStory.ToolKit", "Menus", true),

        new Namespace("Microsoft.AspNetCore.Components", ""),
        new Namespace("Microsoft.AspNetCore.Components.Forms", ""),
        new Namespace("Microsoft.AspNetCore.Components", "Forms"),
    ];

    private static readonly List<Namespace> DynamicNamespaces = [];

    // Method to add namespaces from Program.cs
    public static void RegisterNamespaces(IEnumerable<Namespace> namespaces)
    {
        DynamicNamespaces.AddRange([.. namespaces.Except(DynamicNamespaces)]);
    }

    [SuppressMessage("Trimming", "IL2057:Unrecognized value passed to the parameter of method. It's not possible to guarantee the availability of the target type.", Justification = "<Pending>")]
    [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "<Pending>")]
    internal static Type? FindComponentType(string componentName)
    {
        foreach (var ns in PredefinedNamespaces.Concat(DynamicNamespaces))
        {
            var assembly = ns.ThisProject || string.IsNullOrWhiteSpace(ns.ProjectName) ? Assembly.GetExecutingAssembly() : Assembly.Load(ns.ProjectName);
            var fullTypeName = string.Join('.', new[] { ns.ProjectName, ns.NamespaceWithoutProjectName, componentName }.Where(name => !string.IsNullOrWhiteSpace(name)));
            var componentType = assembly.GetType(fullTypeName) ?? assembly.GetType($"{fullTypeName}`1[[{typeof(string).AssemblyQualifiedName}]]");
            if (componentType is not null) return componentType;
        }

        return Type.GetType(componentName);
    }
}

/// <summary>
/// The class that represents the full name of a namespace.
/// </summary>
public record Namespace
{
    public Namespace(string projectName, string namespaceWithoutProjectName, bool thisProject = false)
    {
        this.ProjectName = projectName;
        this.NamespaceWithoutProjectName = namespaceWithoutProjectName;
        this.ThisProject = thisProject;
    }

    public string? ProjectName { get; set; }

    public string? NamespaceWithoutProjectName { get; set; }

    public bool ThisProject { get; set; } = false;
}
