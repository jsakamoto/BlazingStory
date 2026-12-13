using BlazingStory.Abstractions;
using BlazingStory.Addons;
using BlazingStory.Addons.Internals;
using BlazingStory.Internals.Components.SideBar.NavigationTree;
using BlazingStory.Internals.Components.SideBar.SearchAndHistory;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Services.Command;
using BlazingStory.Internals.Services.Navigation;
using BlazingStory.Test._Fixtures;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Components.SideBar;

internal class ItemLabelTest
{
    private class TestItemLabel1 : ComponentBase, IItemLabel
    {
        [Parameter] public INavigationItem Item { get; set; } = default!;

        [Parameter] public ItemLabelLocation Location { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "i");
            builder.AddAttribute(1, "class", "test-label-1");
            builder.AddContent(2, $"{this.Location}:{this.Item.Caption}");
            builder.CloseElement();
        }
    }

    private class TestItemLabel2 : ComponentBase, IItemLabel
    {
        [Parameter] public INavigationItem Item { get; set; } = default!;

        [Parameter] public ItemLabelLocation Location { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "i");
            builder.AddAttribute(1, "class", "test-label-2");
            builder.CloseElement();
        }
    }

    private class ThrowingItemLabel : ComponentBase, IItemLabel
    {
        [Parameter] public INavigationItem Item { get; set; } = default!;

        [Parameter] public ItemLabelLocation Location { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => throw new InvalidOperationException("Broken item label");
    }

    private static ValueTask<IJSObjectReference> CreateJSObject()
    {
        var jsObject = Substitute.For<IJSObjectReference>();
        jsObject.InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        return ValueTask.FromResult(jsObject);
    }

    private static TestHost CreateHost(Action<IAddonBuilder> addItemLabels)
    {
        var host = new TestHost(services => services.AddScoped<AddonManager>());
        addItemLabels(host.Services.GetRequiredService<AddonManager>());
        host.Services.GetRequiredService<NavigationService>().BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], [], null);
        host.BunitContext.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
        return host;
    }

    private static async Task<IRenderedComponent<NavigationTreeItemComponent>> RenderTreeAsync(TestHost host)
    {
        var root = await host.Services.GetRequiredService<NavigationService>().GetRootAsync();
        return host.BunitContext.Render<NavigationTreeItemComponent>(p => p.Add(x => x.Item, root).Add(x => x.SubHeading, true));
    }

    [Test]
    public async Task NavigationTree_RendersItemLabelsForMatchedItems_Test()
    {
        // Given
        await using var host = CreateHost(addons => addons.AddItemLabel<TestItemLabel1>(order: 0, (item, _) => item.Type == NavigationItemType.Story));

        // When
        var cut = await RenderTreeAsync(host);

        // Then
        cut.FindAll(".test-label-1").Select(label => label.TextContent).Is(
            "NavigationTree:Default Button",
            "NavigationTree:Primary Button",
            "NavigationTree:Select");
    }

    [Test]
    public async Task NavigationTree_RendersItemLabelsInOrder_Test()
    {
        // Given
        await using var host = CreateHost(addons =>
        {
            addons.AddItemLabel<TestItemLabel2>(order: 200, (item, _) => item.Type == NavigationItemType.Component);
            addons.AddItemLabel<TestItemLabel1>(order: 100, (item, _) => item.Type == NavigationItemType.Component);
        });

        // When
        var cut = await RenderTreeAsync(host);

        // Then
        cut.FindAll(".item-labels").Select(labels => string.Join(' ', labels.Children.Select(label => label.ClassName))).Is(
            "test-label-1 test-label-2",
            "test-label-1 test-label-2");
    }

    [Test]
    public async Task NavigationTree_RendersItemLabelsOfSameOrderInRegistrationOrder_Test()
    {
        // Given
        await using var host = CreateHost(addons =>
        {
            addons.AddItemLabel<TestItemLabel2>(order: 100, (item, _) => item.Type == NavigationItemType.Component);
            addons.AddItemLabel<TestItemLabel1>(order: 100, (item, _) => item.Type == NavigationItemType.Component);
        });

        // When
        var cut = await RenderTreeAsync(host);

        // Then
        cut.FindAll(".item-labels").Select(labels => string.Join(' ', labels.Children.Select(label => label.ClassName))).Is(
            "test-label-2 test-label-1",
            "test-label-2 test-label-1");
    }

    [Test]
    public async Task NavigationTree_ItemLabelThrows_ShowsErrorInsteadOfTree_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddScoped<AddonManager>().AddHotKeys2().AddScoped<CommandService>());
        IAddonBuilder addons = host.Services.GetRequiredService<AddonManager>();
        addons.AddItemLabel<ThrowingItemLabel>(order: 0, (_, _) => true);
        // The hot keys of the commands keep JavaScript objects, and dispose them at the end.
        host.Services.GetRequiredService<IJSRuntime>().InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        // The navigation tree subscribes to these commands, which the main layout registers in the app.
        CommandType[] commandTypes = [CommandType.PreviousComponent, CommandType.NextComponent, CommandType.PreviousStory, CommandType.NextStory, CommandType.CollapseAll];
        await host.Services.GetRequiredService<CommandService>().Commands.EnsureInitializedAsync(() => commandTypes.Select(type => (type, new Command(type.ToString()))));
        var root = host.Services.GetRequiredService<NavigationService>().BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], [], null);
        host.BunitContext.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
        host.BunitContext.RenderTree.Add<CascadingValue<QueryRouteData>>(p => p.Add(p => p.Value, new QueryRouteData("docs", "examples-button--docs")));

        // When
        var cut = host.BunitContext.Render<NavigationTree>(p => p.Add(x => x.NavigationRoot, root));

        // Then
        cut.Find(".explorer-menu").TextContent.Trim().Is("The navigation tree stopped because of an error.");
    }

    [Test]
    public async Task NavigationTree_DoesNotRenderItemLabelsForOtherLocation_Test()
    {
        // Given
        await using var host = CreateHost(addons => addons.AddItemLabel<TestItemLabel1>(order: 0, (_, location) => location == ItemLabelLocation.NavigationList));

        // When
        var cut = await RenderTreeAsync(host);

        // Then
        cut.FindAll(".item-labels").Count.Is(0);
    }

    [Test]
    public async Task NavigationList_RendersItemLabels_Test()
    {
        // Given
        await using var host = CreateHost(addons => addons.AddItemLabel<TestItemLabel1>(order: 0, (_, location) => location == ItemLabelLocation.NavigationList));
        var searchResults = host.Services.GetRequiredService<NavigationService>().Search(["Select"]);

        // When
        var cut = host.BunitContext.Render<NavigationList>(p => p.Add(x => x.Items, searchResults));

        // Then
        cut.FindAll(".test-label-1").Select(label => label.TextContent).Is("NavigationList:Select");
    }

    [Test]
    public async Task NavigationList_ItemLabelThrows_ShowsErrorInsteadOfList_Test()
    {
        // Given
        await using var host = CreateHost(addons => addons.AddItemLabel<ThrowingItemLabel>(order: 0, (_, _) => true));
        var searchResults = host.Services.GetRequiredService<NavigationService>().Search(["Select"]);

        // When
        var cut = host.BunitContext.Render<NavigationList>(p => p.Add(x => x.Items, searchResults));

        // Then
        cut.Find(".navigation-list-error").TextContent.Is("This list stopped because of an error.");
    }
}
