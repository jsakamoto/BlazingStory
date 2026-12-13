namespace BlazingStory.Addons.BuiltIns.TagBadges;

/// <summary>
/// Registers the components that show the tags of stories as badges in the sidebar and the toolbar.
/// </summary>
internal class TagBadgesAddon : IAddon
{
    /// <summary>
    /// Registers <see cref="TagBadgeItemLabel"/> and <see cref="TagBadgeToolbarContent"/> with the provided builder.
    /// </summary>
    /// <param name="builder">The addon builder used to register the components.</param>
    public void Initialize(IAddonBuilder builder)
    {
        builder.AddItemLabel<TagBadgeItemLabel>(order: 100, (item, _) => item.Tags.Count > 0);
        builder.AddToolbarContent<TagBadgeToolbarContent>(order: 900, viewMode => viewMode is ViewMode.Docs or ViewMode.Story);
    }
}
