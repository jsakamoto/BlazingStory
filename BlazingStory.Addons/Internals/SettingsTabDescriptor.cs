using System.Diagnostics.CodeAnalysis;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.Addons.Internals;

/// <summary>
/// Describes a tab of the settings page, including its order, name in the URL, caption, and component type.
/// </summary>
internal class SettingsTabDescriptor
{
    internal readonly int Order;

    internal readonly string Name;

    internal readonly string Caption;

    [DynamicallyAccessedMembers(All)]
    internal readonly Type ComponentType;

    /// <summary>
    /// Initializes a new instance of <see cref="SettingsTabDescriptor"/>.
    /// </summary>
    /// <param name="order">The display order relative to other settings tabs.</param>
    /// <param name="name">The name of the tab in the URL, such as "about" of "?path=/settings/about".</param>
    /// <param name="caption">The text of the tab and of its menu item.</param>
    /// <param name="settingsTabComponentType">The Blazor component type used to render the content of the tab.</param>
    internal SettingsTabDescriptor(int order, string name, string caption, [DynamicallyAccessedMembers(All)] Type settingsTabComponentType)
    {
        this.Order = order;
        this.Name = name;
        this.Caption = caption;
        this.ComponentType = settingsTabComponentType;
    }

    /// <summary>
    /// Returns the URL that opens this tab.
    /// </summary>
    internal string GetNavigationUrl() => $"./?path=/settings/{Uri.EscapeDataString(this.Name)}";
}
