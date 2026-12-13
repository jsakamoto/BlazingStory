using BlazingStory.ToolKit.Icons;

namespace BlazingStory.Addons.BuiltIns.TagBadges;

/// <summary>
/// Describes the badge that is shown for a tag.
/// </summary>
public class TagBadge
{
    /// <summary>
    /// Gets the tag that this badge is shown for (ex. "beta"). A value that ends with ":*" matches every tag that starts with the part before "*" (ex. "version:*").
    /// </summary>
    public required string Tag { get; init; }

    /// <summary>
    /// Gets the text of the badge. If it is <see langword="null"/>, the badge shows the tag, or the part after ":" for a value that ends with ":*".
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Gets the color of the badge.
    /// </summary>
    public BadgeColor Color { get; init; }

    /// <summary>
    /// Returns the text of this badge for the given tag, or <see langword="null"/> if this badge does not match the tag.
    /// </summary>
    /// <param name="tag">The tag to match.</param>
    internal string? GetText(string tag)
    {
        if (!this.Tag.EndsWith(":*", StringComparison.Ordinal)) return tag == this.Tag ? this.Text ?? tag : null;
        var prefix = this.Tag[..^1];
        return tag.Length > prefix.Length && tag.StartsWith(prefix, StringComparison.Ordinal) ? this.Text ?? tag[prefix.Length..] : null;
    }
}
