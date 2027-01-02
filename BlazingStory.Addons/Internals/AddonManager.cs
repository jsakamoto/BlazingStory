using System.Diagnostics.CodeAnalysis;
using BlazingStory.Abstractions;
using Microsoft.AspNetCore.Components;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.Addons.Internals;

/// <summary>
/// Manages the registration and retrieval of addon toolbar content, panels, preview decorators, item labels, and settings tabs.
/// </summary>
internal class AddonManager : IAddonBuilder, IDisposable
{
    private readonly List<ToolbarContentDescriptor> _toolbarContents = [];

    private readonly List<PanelDescriptor> _panels = [];

    private readonly List<PreviewDecoratorDescriptor> _previewDecorators = [];

    private readonly List<ItemLabelDescriptor> _itemLabels = [];

    private readonly List<SettingsTabDescriptor> _settingsTabs = [];

    internal event EventHandler? GlobalArgumentsChanged;

    /// <summary>
    /// Initializes all addons registered in the given <see cref="AddonStore"/>.
    /// </summary>
    /// <param name="addonStore">The store containing the addons to initialize.</param>
    internal void Initialize(AddonStore addonStore)
    {
        foreach (var addon in addonStore.GetAddons())
        {
            addon.Initialize(this);
        }
    }

    void IAddonBuilder.AddToolbarContent<[DynamicallyAccessedMembers(All)] TToolbarContentComponent>(int order, Func<ViewMode, bool> match)
    {
        var toolbarContentDescriptor = new ToolbarContentDescriptor(order, match, typeof(TToolbarContentComponent));
        toolbarContentDescriptor.Globals.ArgumentsChanged += this.OnGlobalArgumentsChanged;
        this._toolbarContents.Add(toolbarContentDescriptor);
    }

    void IAddonBuilder.AddPanel<[DynamicallyAccessedMembers(All)] TPanelComponent>(int order, Func<ViewMode, bool> match)
    {
        var panelDescriptor = new PanelDescriptor(order, match, typeof(TPanelComponent));
        //panelDescriptor.Globals.ArgumentsChanged += this.OnGlobalArgumentsChanged;
        this._panels.Add(panelDescriptor);
    }

    void IAddonBuilder.AddPreviewDecorator<[DynamicallyAccessedMembers(All)] TPreviewDecoratorComponent>()
    {
        var previewDecoratorDescriptor = new PreviewDecoratorDescriptor(typeof(TPreviewDecoratorComponent));
        this._previewDecorators.Add(previewDecoratorDescriptor);
    }

    void IAddonBuilder.AddItemLabel<[DynamicallyAccessedMembers(All)] TItemLabelComponent>(int order, Func<INavigationItem, ItemLabelLocation, bool> match)
    {
        // Keep the list sorted by order, and keep the registration order for the same order.
        var index = this._itemLabels.FindLastIndex(x => x.Order <= order) + 1;
        this._itemLabels.Insert(index, new ItemLabelDescriptor(order, match, typeof(TItemLabelComponent)));
    }

    void IAddonBuilder.AddSettingsTab<[DynamicallyAccessedMembers(All)] TSettingsTabComponent>(int order, string name, string caption)
    {
        this._settingsTabs.Add(new SettingsTabDescriptor(order, name, caption, typeof(TSettingsTabComponent)));
    }

    /// <summary>
    /// Returns a fragment that renders the item labels that match the given item and location, or <c>null</c> if none match.
    /// </summary>
    /// <param name="item">The navigation item to render the labels for.</param>
    /// <param name="location">The place where the labels are rendered.</param>
    internal RenderFragment? RenderItemLabels(INavigationItem item, ItemLabelLocation location)
    {
        var itemLabels = this._itemLabels.Where(x => x.Match(item, location)).ToArray();
        if (itemLabels.Length == 0) return null;
        return builder =>
        {
            foreach (var itemLabel in itemLabels)
            {
                builder.OpenComponent(0, itemLabel.ComponentType);
                builder.SetKey(itemLabel);
                builder.AddComponentParameter(1, nameof(IItemLabel.Item), item);
                builder.AddComponentParameter(2, nameof(IItemLabel.Location), location);
                builder.CloseComponent();
            }
        };
    }

    /// <summary>
    /// Returns the toolbar content descriptors that match the given view mode, ordered by <c>Order</c>.
    /// </summary>
    /// <param name="viewMode">The current view mode to filter by.</param>
    internal IEnumerable<ToolbarContentDescriptor> GetToolbarContents(ViewMode viewMode)
    {
        return this._toolbarContents.Where(x => x.Match(viewMode)).OrderBy(x => x.Order);
    }

    /// <summary>
    /// Gets the global arguments of all the toolbar contents that match the given view mode, which the preview receives.
    /// </summary>
    /// <param name="viewMode">The view mode to filter toolbar contents by.</param>
    internal IReadOnlyDictionary<string, object?> GetGlobalArguments(ViewMode viewMode)
    {
        return this.GetToolbarContents(viewMode).SelectMany(x => x.Globals).ToDictionary(x => x.Key, x => x.Value);
    }

    /// <summary>
    /// Returns the panel descriptors that match the given view mode, ordered by <c>Order</c>.
    /// </summary>
    /// <param name="viewMode">The current view mode to filter by.</param>
    internal IEnumerable<PanelDescriptor> GetPanels(ViewMode viewMode)
    {
        return this._panels.Where(x => x.Match(viewMode)).OrderBy(x => x.Order);
    }

    /// <summary>
    /// Returns all registered preview decorator descriptors.
    /// </summary>
    internal IEnumerable<PreviewDecoratorDescriptor> GetPreviewDecorators()
    {
        return this._previewDecorators;
    }

    /// <summary>
    /// Returns the registered settings tab descriptors, ordered by <c>Order</c>.
    /// </summary>
    internal IEnumerable<SettingsTabDescriptor> GetSettingsTabs()
    {
        return this._settingsTabs.OrderBy(x => x.Order);
    }

    private void OnGlobalArgumentsChanged(object? sender, EventArgs args)
    {
        this.GlobalArgumentsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        this._toolbarContents.ForEach(x => x.Globals.ArgumentsChanged -= this.OnGlobalArgumentsChanged);
    }
}
