using BlazingStory.Abstractions;

namespace BlazingStory.Addons;

/// <summary>
/// Represents a component that is rendered next to the caption of a navigation item.
/// Mark both properties with the <see cref="Microsoft.AspNetCore.Components.ParameterAttribute"/>.
/// </summary>
public interface IItemLabel
{
    /// <summary>
    /// Gets or sets the navigation item that this label is rendered for.
    /// </summary>
    INavigationItem Item { get; set; }

    /// <summary>
    /// Gets or sets the place where this label is rendered.
    /// </summary>
    ItemLabelLocation Location { get; set; }
}
