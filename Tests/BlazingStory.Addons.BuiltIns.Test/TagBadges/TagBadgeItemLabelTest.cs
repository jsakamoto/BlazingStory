using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.TagBadges;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace BlazingStory.Addons.BuiltIns.Test.TagBadges;

internal class TagBadgeItemLabelTest
{
    private record TestItem(IReadOnlyList<string> Tags, INavigationItem? Parent = null) : INavigationItem
    {
        public NavigationItemType Type => NavigationItemType.Story;
        public string Caption => "";
        public string NavigationPath => "";
        public IStory? Story => null;
        public Type? ComponentType => null;
    }

    // The component shows "Beta", and its story has the same tags.
    [TestCase(ItemLabelLocation.NavigationTree, "1.2.0")]
    [TestCase(ItemLabelLocation.NavigationList, "Beta")]
    public void Render_SkipsBadgeOfParentOnlyInNavigationTree_Test(ItemLabelLocation location, string expected)
    {
        // Given
        using var ctx = new BunitContext();
        var services = new ServiceCollection().AddSingleton(new TagBadgeOptions()).BuildServiceProvider();
        ctx.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, services));
        var component = new TestItem(["beta", "version:1.2.0"]);
        var story = new TestItem(["beta", "version:1.2.0"], Parent: component);

        // When
        var cut = ctx.Render<TagBadgeItemLabel>(p => p.Add(x => x.Item, story).Add(x => x.Location, location));

        // Then
        cut.FindAll(".color-badge").Select(badge => badge.TextContent).Is(expected);
    }
}
