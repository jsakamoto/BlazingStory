using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.TagBadges;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace BlazingStory.Addons.BuiltIns.Test.TagBadges;

internal class TagBadgeToolbarContentTest
{
    private record TestItem(IReadOnlyList<string> Tags, Type? ComponentType) : INavigationItem
    {
        public NavigationItemType Type => NavigationItemType.Story;
        public string Caption => "";
        public string NavigationPath => "";
        public INavigationItem? Parent => null;
        public IStory? Story => null;
    }

    [Obsolete("Use another component.")]
    private class ObsoleteComponent { }

    private static IRenderedComponent<TagBadgeToolbarContent> Render(BunitContext ctx, INavigationItem item)
    {
        var services = new ServiceCollection().AddSingleton(new TagBadgeOptions()).BuildServiceProvider();
        ctx.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, services));
        ctx.RenderTree.Add<CascadingValue<INavigationItem>>(p => p.Add(p => p.Value, item));
        return ctx.Render<TagBadgeToolbarContent>();
    }

    [Test]
    public void Render_ShowsEveryBadgeOfItem_Test()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, new TestItem(["version:1.2.0", "foo", "beta"], ComponentType: null));
        cut.FindAll(".color-badge").Select(badge => badge.TextContent).Is("Beta", "1.2.0");
    }

    [Test]
    public void Render_DeprecatedBadgeOfObsoleteComponent_HasMessageAsTooltip_Test()
    {
        using var ctx = new BunitContext();
#pragma warning disable CS0618
        var cut = Render(ctx, new TestItem(["deprecated", "beta"], typeof(ObsoleteComponent)));
#pragma warning restore CS0618
        cut.FindAll(".color-badge").Select(badge => (badge.TextContent, badge.GetAttribute("title"))).Is(
            ("Beta", null),
            ("Deprecated", "Use another component."));
    }
}
