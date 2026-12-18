using AngleSharp.Dom;
using BlazingStory.Abstractions;
using BlazingStory.Internals.Components.SideBar;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Services.Navigation;
using BlazingStory.Test._Fixtures;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Components.SideBar;

internal class TagFilterTest
{
    private static ValueTask<IJSObjectReference> CreateJSObject()
    {
        var jsObject = Substitute.For<IJSObjectReference>();
        jsObject.InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        return ValueTask.FromResult(jsObject);
    }

    private static async Task<(IRenderedComponent<TagFilter> Cut, NavigationTreeItem Root)> RenderAsync(TestHost host)
    {
        // The popup menu and its hot key keep JavaScript objects.
        var jsRuntime = host.Services.GetRequiredService<IJSRuntime>();
        jsRuntime.InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        host.BunitContext.Services.AddSingleton(jsRuntime);

        var root = host.Services.GetRequiredService<NavigationService>()
            .BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), TestHelper.GetExampleCustomPages1(host.Services), [], null);
        host.BunitContext.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
        var cut = host.BunitContext.Render<TagFilter>(p => p.Add(x => x.NavigationRoot, root));
        await cut.Find(".popup-menu-trigger-content").ClickAsync();
        return (cut, root);
    }

    private static IEnumerable<string> GetMenuItems(IRenderedComponent<TagFilter> cut) => cut.FindAll(".check-menu-item").Select(item =>
        string.Join(' ', item.QuerySelector("label")!.TextContent.Replace(" (excluded)", "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) +
        (item.ClassList.Contains("excluded") ? " (excluded)" : item.QuerySelector("input")!.IsChecked() ? " (checked)" : ""));

    private static IElement GetMenuItem(IRenderedComponent<TagFilter> cut, string text) => cut.FindAll(".check-menu-item")
        .Single(item => item.QuerySelector("label")!.TextContent.Trim().StartsWith(text));

    private static Task ToggleAsync(IRenderedComponent<TagFilter> cut, string text) => GetMenuItem(cut, text).QuerySelector("input")!.ChangeAsync(new() { Value = true });

    private static Task ToggleExclusionAsync(IRenderedComponent<TagFilter> cut, string text) => GetMenuItem(cut, text).QuerySelector(".exclusion-button")!.ClickAsync();

    private static IElement GetToggleAllItem(IRenderedComponent<TagFilter> cut) => cut.FindAll(".menu-item")[0];

    private static string[] GetVisiblePaths(NavigationTreeItem root) => [.. root.EnumAll().Where(item => item.IsPage && !item.Hidden).Select(item => item.NavigationPath)];

    [Test]
    public async Task ShowsTagsWithCounts_Test()
    {
        await using var host = new TestHost(services => services.AddHotKeys2());
        var (cut, _) = await RenderAsync(host);
        GetMenuItems(cut).Is("Documentation 4", "beta 2", "new 1");
    }

    [Test]
    public async Task FiltersNavigationTree_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddHotKeys2());
        var (cut, root) = await RenderAsync(host);
        var allPaths = GetVisiblePaths(root);

        // When / Then: the tags are combined with OR.
        await ToggleAsync(cut, "new");
        GetVisiblePaths(root).Is("/story/examples-button--primary-button");
        await ToggleAsync(cut, "beta");
        GetVisiblePaths(root).Is("/docs/examples-button--docs", "/story/examples-button--default-button", "/story/examples-button--primary-button");

        // "Documentation" is combined with the tags with AND.
        await ToggleAsync(cut, "Documentation");
        GetVisiblePaths(root).Is("/docs/examples-button--docs");
        GetMenuItems(cut).Is("Documentation 4 (checked)", "beta 2 (checked)", "new 1 (checked)");

        await ToggleAsync(cut, "new");
        await ToggleAsync(cut, "beta");
        GetVisiblePaths(root).Is("/custom/welcome", "/custom/examples-getting-started", "/docs/examples-button--docs", "/docs/examples-select--docs");

        // "Clear filters" shows everything again, and then the item changes to "Select all".
        GetToggleAllItem(cut).TextContent.Trim().Is("Clear filters");
        await GetToggleAllItem(cut).ClickAsync();
        GetVisiblePaths(root).Is(allPaths);
        GetMenuItems(cut).Is("Documentation 4", "beta 2", "new 1");

        // "Select all" checks every item, and the popup menu stays open.
        GetToggleAllItem(cut).TextContent.Trim().Is("Select all");
        await GetToggleAllItem(cut).ClickAsync();
        GetMenuItems(cut).Is("Documentation 4 (checked)", "beta 2 (checked)", "new 1 (checked)");
        GetVisiblePaths(root).Is("/docs/examples-button--docs");
        GetToggleAllItem(cut).TextContent.Trim().Is("Clear filters");
    }

    [Test]
    public async Task ExcludesItems_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddHotKeys2());
        var (cut, root) = await RenderAsync(host);

        // When / Then: an excluded tag hides the pages that have it.
        await ToggleExclusionAsync(cut, "beta");
        GetMenuItems(cut).Is("Documentation 4", "beta 2 (excluded)", "new 1");
        GetMenuItem(cut, "beta").QuerySelector(".exclusion-button")!.TextContent.Is("Include");
        GetVisiblePaths(root).Is("/custom/welcome", "/custom/examples-getting-started", "/story/examples-button--primary-button", "/docs/examples-select--docs", "/story/examples-select--select");

        await ToggleExclusionAsync(cut, "Documentation");
        GetVisiblePaths(root).Is("/story/examples-button--primary-button", "/story/examples-select--select");

        // The exclusions are combined with the included tags with AND.
        await ToggleAsync(cut, "new");
        GetVisiblePaths(root).Is("/story/examples-button--primary-button");

        // The checkbox of an excluded item clears it.
        await ToggleAsync(cut, "beta");
        GetMenuItems(cut).Is("Documentation 4 (excluded)", "beta 2", "new 1 (checked)");

        // The "Include" button changes an excluded item to an included one.
        await ToggleExclusionAsync(cut, "Documentation");
        GetMenuItems(cut).Is("Documentation 4 (checked)", "beta 2", "new 1 (checked)");
        GetVisiblePaths(root).Is();
        root.Hidden.IsTrue();
    }

    [Test]
    public async Task KeepsSelectionInUrl_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddHotKeys2());
        var navMan = host.Services.GetRequiredService<TestNavigationManager>();
        navMan.SetUrls("http://localhost/", "http://localhost/?path=/docs/examples-button--docs");
        var (cut, _) = await RenderAsync(host);
        var navService = host.Services.GetRequiredService<NavigationService>();
        var selectItem = new NavigationListItem { Id = 0, Caption = "", Type = NavigationItemType.Story, NavigationPath = "/story/examples-select--select", Segments = [] };

        // When / Then: the URL of the current page and the links to other pages get the selection.
        await ToggleAsync(cut, "beta");
        await ToggleExclusionAsync(cut, "new");
        navMan.Uri.Is("http://localhost/?path=/docs/examples-button--docs&tags=beta,!new");
        navService.GetNavigationUrl(selectItem).Is("./?path=/story/examples-select--select&tags=beta,!new");

        // A page without the query, such as the About page, also gets it.
        navMan.SetUrls("http://localhost/", "http://localhost/?path=/settings/about");
        await ToggleAsync(cut, "beta");
        navMan.Uri.Is("http://localhost/?path=/settings/about&tags=!new");

        // The query is removed when nothing is selected.
        await GetToggleAllItem(cut).ClickAsync();
        navMan.Uri.Is("http://localhost/?path=/settings/about");
        navService.GetNavigationUrl(selectItem).Is("./?path=/story/examples-select--select");
    }

    [Test]
    public async Task RestoresSelectionFromUrl_Test()
    {
        await using var host = new TestHost(services => services.AddHotKeys2());
        host.Services.GetRequiredService<TestNavigationManager>().SetUrls("http://localhost/", "http://localhost/?path=/docs/examples-button--docs&tags=new,!beta,removed-tag,!removed-tag");
        var (cut, root) = await RenderAsync(host);
        GetMenuItems(cut).Is("Documentation 4", "beta 2 (excluded)", "new 1 (checked)");
        GetVisiblePaths(root).Is("/story/examples-button--primary-button");
        host.Services.GetRequiredService<NavigationService>().KeptQuery.Is("tags=new,!beta");
    }

    [Test]
    public async Task RestoresSelectionFromUrl_AllTagsAreRemoved_Test()
    {
        await using var host = new TestHost(services => services.AddHotKeys2());
        host.Services.GetRequiredService<TestNavigationManager>().SetUrls("http://localhost/", "http://localhost/?tags=removed-tag");
        var (_, root) = await RenderAsync(host);
        root.EnumAll().Any(item => item.Hidden).IsFalse();
    }
}
