namespace BlazingStory.Addons;

/// <summary>
/// Specifies the current display mode of the BlazingStory canvas.<br/>
/// Inside a preview frame, a nullable value of this type is cascaded to the stories and the preview decorators.
/// It tells which page shows the frame. It is <see langword="null"/> when no page of Blazing Story shows the frame, for example when the frame is opened in a new tab.
/// </summary>
public enum ViewMode
{
    /// <summary>The documentation page view.</summary>
    Docs,
    /// <summary>The individual story canvas view.</summary>
    Story,
    /// <summary>A custom page view defined by the user.</summary>
    CustomPage
}
