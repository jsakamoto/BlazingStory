using System.Diagnostics.CodeAnalysis;
using BlazingStory.Abstractions;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.Addons.Internals;

/// <summary>
/// Describes a registered item label component, including its order, visibility predicate, and component type.
/// </summary>
internal class ItemLabelDescriptor
{
    internal readonly int Order;

    internal readonly Func<INavigationItem, ItemLabelLocation, bool> Match;

    [DynamicallyAccessedMembers(All)]
    internal readonly Type ComponentType;

    /// <summary>
    /// Initializes a new instance of <see cref="ItemLabelDescriptor"/>.
    /// </summary>
    /// <param name="order">The display order relative to other item labels.</param>
    /// <param name="match">A predicate that determines whether this label is rendered for a given item and location.</param>
    /// <param name="itemLabelComponentType">The Blazor component type used to render the label.</param>
    internal ItemLabelDescriptor(int order, Func<INavigationItem, ItemLabelLocation, bool> match, [DynamicallyAccessedMembers(All)] Type itemLabelComponentType)
    {
        this.Order = order;
        this.Match = match;
        this.ComponentType = itemLabelComponentType;
    }
}
