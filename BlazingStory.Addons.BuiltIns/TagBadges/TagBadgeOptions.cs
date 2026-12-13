using BlazingStory.Abstractions;
using BlazingStory.ToolKit.Icons;

namespace BlazingStory.Addons.BuiltIns.TagBadges;

/// <summary>
/// Specifies which tags are shown as badges in the sidebar and the toolbar.
/// Register an instance with <c>builder.Services</c> in the <c>OnInitialize</c> callback of <c>BlazingStoryApp</c> to replace the default one.
/// </summary>
public class TagBadgeOptions
{
    /// <summary>
    /// Gets or sets the badges in the order of priority. A new instance starts with the default badges.
    /// </summary>
    public List<TagBadge> Badges { get; set; } = [
        new() { Tag = "new", Text = "New", Color = BadgeColor.Green },
        new() { Tag = "alpha", Text = "Alpha", Color = BadgeColor.Purple },
        new() { Tag = "beta", Text = "Beta", Color = BadgeColor.Purple },
        new() { Tag = "rc", Text = "RC", Color = BadgeColor.Purple },
        new() { Tag = "experimental", Text = "Experimental", Color = BadgeColor.Purple },
        new() { Tag = "deprecated", Text = "Deprecated", Color = BadgeColor.Orange },
        new() { Tag = "outdated", Text = "Outdated", Color = BadgeColor.Red },
        new() { Tag = "danger", Text = "Danger", Color = BadgeColor.Red },
        new() { Tag = "code-only", Text = "Code only", Color = BadgeColor.Grey },
        new() { Tag = "version:*", Color = BadgeColor.Turquoise },
        new() { Tag = "v:*", Color = BadgeColor.Turquoise },
    ];

    /// <summary>
    /// Returns the badges for the given tags in the order of <see cref="Badges"/>. Each tag gets the first badge that matches it.
    /// </summary>
    /// <param name="tags">The tags of a navigation item.</param>
    internal IEnumerable<(string Tag, string Text, BadgeColor Color)> GetBadges(IEnumerable<string> tags)
    {
        var matchedTags = new HashSet<string>();
        foreach (var badge in this.Badges)
        {
            foreach (var tag in tags)
            {
                var text = badge.GetText(tag);
                if (text != null && matchedTags.Add(tag)) yield return (tag, text, badge.Color);
            }
        }
    }

    /// <summary>
    /// Returns the one badge that the sidebar shows for the given item, or <see langword="null"/> if it shows none.
    /// </summary>
    /// <param name="item">The navigation item.</param>
    /// <param name="skipParentBadge">Whether to skip the badge that the parent item shows.</param>
    internal (string Tag, string Text, BadgeColor Color)? GetSidebarBadge(INavigationItem item, bool skipParentBadge)
    {
        var parentTag = skipParentBadge && item.Parent is not null ? this.GetSidebarBadge(item.Parent, skipParentBadge)?.Tag : null;
        foreach (var badge in this.GetBadges(item.Tags))
        {
            if (badge.Tag != parentTag) return badge;
        }
        return null;
    }
}
