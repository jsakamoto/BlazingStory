namespace BlazingStory.Abstractions;

/// <summary>
/// The kind of an item in the navigation tree of the sidebar.
/// </summary>
public enum NavigationItemType
{
    /// <summary>
    /// A folder that groups other items.
    /// </summary>
    Container,

    /// <summary>
    /// A component, which groups its Docs page and its stories.
    /// </summary>
    Component,

    /// <summary>
    /// A story of a component.
    /// </summary>
    Story,

    /// <summary>
    /// The Docs page of a component.
    /// </summary>
    Docs,

    /// <summary>
    /// A custom page.
    /// </summary>
    CustomPage
}
