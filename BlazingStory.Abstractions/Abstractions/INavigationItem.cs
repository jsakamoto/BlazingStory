namespace BlazingStory.Abstractions;

/// <summary>
/// Represents an item in the navigation tree of the sidebar.
/// </summary>
public interface INavigationItem
{
    /// <summary>
    /// Gets the kind of this item.
    /// </summary>
    NavigationItemType Type { get; }

    /// <summary>
    /// Gets the text shown for this item (ex. "Primary").
    /// </summary>
    string Caption { get; }

    /// <summary>
    /// Gets the navigation path of this item (ex. "examples-button--primary"). For a story, a Docs page, or a custom page, it is also the ID in the story index.
    /// </summary>
    string NavigationPath { get; }

    /// <summary>
    /// Gets the tags of this item.
    /// </summary>
    IReadOnlyList<string> Tags { get; }

    /// <summary>
    /// Gets the parent item, or <see langword="null"/> for an item at the top level.
    /// </summary>
    INavigationItem? Parent { get; }

    /// <summary>
    /// Gets the story of this item, or <see langword="null"/> when this item is not a story.
    /// </summary>
    IStory? Story { get; }

    /// <summary>
    /// Gets the type of the target UI component of this item, or <see langword="null"/> when this item is not a component, its Docs page, or its story.
    /// </summary>
    Type? ComponentType { get; }
}
