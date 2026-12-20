namespace BlazingStory.Internals.Components.Menus;

/// <summary>
/// The state of a <see cref="CheckMenuItem"/>.
/// </summary>
public enum CheckState
{
    /// <summary>
    /// The item is not checked.
    /// </summary>
    Unchecked,

    /// <summary>
    /// The item is checked, and it includes the things that match it.
    /// </summary>
    Included,

    /// <summary>
    /// The item is checked, and it excludes the things that match it.
    /// </summary>
    Excluded,
}
