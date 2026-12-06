using BlazingStory.Abstractions;

namespace BlazingStory.Addons.BuiltIns.Panel.Accessibility;

/// <summary>
/// Registers the Accessibility panel and its preview decorator with the addon builder.
/// </summary>
internal class AccessibilityPanelAddon : IAddon
{
    internal static class Message
    {
        public const string RunAxe = "Addons.BuiltIns.AccessibilityPanel.RunAxe";

        /// <summary>
        /// The prefix of the message that carries the object URL of an axe result and the key of the scanned story, separated by a space.
        /// </summary>
        public const string AxeResult = "Addons.BuiltIns.AccessibilityPanel.AxeResult:";
    }

    /// <summary>
    /// Gets the key that identifies a story in both the manager window and the preview frame, which have different <see cref="IStory"/> instances.
    /// </summary>
    internal static string GetStoryKey(IStory story) => $"{story.Title}/{story.Name}";

    /// <summary>
    /// Initializes the addon by registering the Accessibility panel and its preview decorator with the provided addon builder.
    /// </summary>
    /// <param name="builder">The addon builder used to register panels and decorators.</param>
    public void Initialize(IAddonBuilder builder)
    {
        builder.AddPanel<AccessibilityPanel>(order: 300, viewMode => viewMode is ViewMode.Story);
        builder.AddPreviewDecorator<AccessibilityPanelPreviewDecorator>();
    }
}
