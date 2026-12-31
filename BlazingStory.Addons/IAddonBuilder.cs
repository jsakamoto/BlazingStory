using System.Diagnostics.CodeAnalysis;
using BlazingStory.Abstractions;
using Microsoft.AspNetCore.Components;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.Addons;

/// <summary>
/// Provides methods for registering addon components such as toolbar content, panels, preview decorators, item labels, and settings tabs.
/// </summary>
public interface IAddonBuilder
{
    /// <summary>
    /// Registers a toolbar content component shown when the current view mode matches.
    /// </summary>
    /// <param name="order">The display order of the toolbar content relative to others.</param>
    /// <param name="match">A predicate that determines whether this content is shown for a given view mode.</param>
    void AddToolbarContent<[DynamicallyAccessedMembers(All)] TToolbarContentComponent>(int order, Func<ViewMode, bool> match);

    /// <summary>
    /// Registers a panel component shown in the addon panel area when the current view mode matches.
    /// </summary>
    /// <param name="order">The display order of the panel relative to others.</param>
    /// <param name="match">A predicate that determines whether this panel is shown for a given view mode.</param>
    void AddPanel<[DynamicallyAccessedMembers(All)] TPanelComponent>(int order, Func<ViewMode, bool> match);

    /// <summary>
    /// Registers a preview decorator component that wraps the story preview.
    /// </summary>
    void AddPreviewDecorator<[DynamicallyAccessedMembers(All)] TPreviewDecoratorComponent>();

    /// <summary>
    /// Registers an item label component rendered next to the caption of each navigation item that matches.
    /// </summary>
    /// <param name="order">The display order of the item label relative to others.</param>
    /// <param name="match">A predicate that determines whether this label is rendered for a given item and location.</param>
    void AddItemLabel<[DynamicallyAccessedMembers(All)] TItemLabelComponent>(int order, Func<INavigationItem, ItemLabelLocation, bool> match)
        where TItemLabelComponent : IComponent, IItemLabel;

    /// <summary>
    /// Registers a component shown as a tab of the settings page, and adds a menu item that opens it to the settings menu of the sidebar.
    /// </summary>
    /// <param name="order">The display order of the tab relative to other registered tabs. The built-in tabs always come first.</param>
    /// <param name="name">The name of the tab in the URL. For example, "mytab" is shown at "?path=/settings/mytab". It must be different from the names of the other tabs, including "about", "release-notes", and "shortcuts".</param>
    /// <param name="caption">The text of the tab and of the menu item.</param>
    void AddSettingsTab<[DynamicallyAccessedMembers(All)] TSettingsTabComponent>(int order, string name, string caption)
        where TSettingsTabComponent : IComponent;
}
