using BlazingStory.Abstractions;
using BlazingStory.Addons;
using BlazingStory.Addons.Internals;
using BlazingStory.Components;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Pages;
using BlazingStory.Internals.Services;
using BlazingStory.Internals.Services.Command;
using BlazingStory.Internals.Services.Navigation;
using BlazingStory.Test._Fixtures;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Pages;

internal class CustomPageTest
{
    private class TestPage : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "Content of the page.");
    }

    private class TestToolbarContent : ComponentBase
    {
        [CascadingParameter] public INavigationItem? NavigationItem { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddMarkupContent(0, $"<i class=\"item\">{this.NavigationItem?.Caption}</i>");
    }

    private static async Task<TestHost> CreateHostAsync()
    {
        var host = new TestHost(services => services.AddHotKeys2().AddScoped<CommandService>().AddScoped<AddonManager>());
        IAddonBuilder addons = host.Services.GetRequiredService<AddonManager>();
        addons.AddToolbarContent<TestToolbarContent>(order: 0, _ => true);
        await host.Services.GetRequiredService<CommandService>().Commands.EnsureInitializedAsync(
            () => Enum.GetValues<CommandType>().Select(type => (type, new Command(type.ToString(), flag: type == CommandType.ToolBarVisible))));
        return host;
    }

    private static IRenderedComponent<CascadingValue<QueryRouteData>> RenderCustomPage(TestHost host)
    {
        CustomPageContainer[] containers = [new(new(typeof(TestPage), new CustomPageAttribute("Guides/Setup")))];
        host.Services.GetRequiredService<NavigationService>().BuildNavigationTree([], containers, null);
        var customPageStore = new CustomPageStore();
        foreach (var container in containers) customPageStore.RegisterCustomPageContainer(container);

        return host.BunitContext.Render<CascadingValue<QueryRouteData>>(parameters => parameters
            .AddCascadingValue(customPageStore)
            .AddCascadingValue<IServiceProvider>(host.Services)
            .AddCascadingValue(new BlazingStoryApp())
            .Add(p => p.Value, new QueryRouteData("custom", "guides-setup"))
            .AddChildContent<CustomPage>());
    }

    [Test]
    public async Task Render_ToolbarContentReceivesNavigationItem_Test()
    {
        await using var host = await CreateHostAsync();

        var cut = RenderCustomPage(host);

        cut.Find(".custom-page-contents").TextContent.Trim().Is("Content of the page.");
        cut.Find(".item").TextContent.Is("Setup");
    }

    [Test]
    public async Task UnknownPage_AfterExistingPage_ShowsNothing_Test()
    {
        // Given
        await using var host = await CreateHostAsync();
        var cut = RenderCustomPage(host);

        // When
        cut.Render(parameters => parameters.Add(p => p.Value, new QueryRouteData("custom", "guides-unknown")).AddChildContent<CustomPage>());

        // Then
        cut.FindAll(".custom-page").Count.Is(0);
    }
}
