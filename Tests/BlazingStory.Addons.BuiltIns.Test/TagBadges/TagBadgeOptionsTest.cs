using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.TagBadges;
using BlazingStory.ToolKit.Icons;

namespace BlazingStory.Addons.BuiltIns.Test.TagBadges;

internal class TagBadgeOptionsTest
{
    private record TestItem(IReadOnlyList<string> Tags, INavigationItem? Parent = null) : INavigationItem
    {
        public NavigationItemType Type => NavigationItemType.Story;
        public string Caption => "";
        public string NavigationPath => "";
        public IStory? Story => null;
        public Type? ComponentType => null;
    }

    [TestCase("beta", "beta", "Beta")]
    [TestCase("beta", "betas", null)]
    [TestCase("version:*", "version:1.2.0", "1.2.0")]
    [TestCase("version:*", "version:", null)]
    [TestCase("version:*", "version", null)]
    public void GetText_Test(string badgeTag, string tag, string? expected)
    {
        var badge = new TagBadge { Tag = badgeTag, Text = badgeTag == "beta" ? "Beta" : null };
        badge.GetText(tag).Is(expected);
    }

    [Test]
    public void GetText_WithoutText_ShowsTag_Test()
    {
        new TagBadge { Tag = "internal" }.GetText("internal").Is("internal");
    }

    [Test]
    public void GetBadges_InOrderOfBadges_Test()
    {
        // "foo" has no badge, and the badges come in the order of the default badges, not of the tags.
        var badges = new TagBadgeOptions().GetBadges(["version:1.2.0", "foo", "deprecated", "new"]);
        badges.Is(
            ("new", "New", BadgeColor.Green),
            ("deprecated", "Deprecated", BadgeColor.Orange),
            ("version:1.2.0", "1.2.0", BadgeColor.Turquoise));
    }

    [Test]
    public void GetBadges_FirstBadgeWinsForEachTag_Test()
    {
        var options = new TagBadgeOptions { Badges = [
            new() { Tag = "beta", Text = "First", Color = BadgeColor.Blue },
            new() { Tag = "beta", Text = "Second", Color = BadgeColor.Red },
        ]};
        options.GetBadges(["beta"]).Is(("beta", "First", BadgeColor.Blue));
    }

    [Test]
    public void GetSidebarBadge_ShowsOnlyFirstBadge_Test()
    {
        var item = new TestItem(["deprecated", "beta"]);
        new TagBadgeOptions().GetSidebarBadge(item, skipParentBadge: true).Is(("beta", "Beta", BadgeColor.Purple));
    }

    [Test]
    public void GetSidebarBadge_SkipsBadgeOfParent_Test()
    {
        // The component shows "Beta", so its story shows the next badge.
        var component = new TestItem(["beta", "version:1.2.0"]);
        var story = new TestItem(["beta", "version:1.2.0"], Parent: component);
        var options = new TagBadgeOptions();

        options.GetSidebarBadge(component, skipParentBadge: true).Is(("beta", "Beta", BadgeColor.Purple));
        options.GetSidebarBadge(story, skipParentBadge: true).Is(("version:1.2.0", "1.2.0", BadgeColor.Turquoise));
        options.GetSidebarBadge(story, skipParentBadge: false).Is(("beta", "Beta", BadgeColor.Purple));
    }

    [Test]
    public void GetSidebarBadge_NoBadge_Test()
    {
        new TagBadgeOptions().GetSidebarBadge(new TestItem(["foo"]), skipParentBadge: true).IsNull();
    }
}
