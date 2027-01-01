using BlazingStory.Addons;
using BlazingStory.Addons.Internals;
using BlazingStory.Components;
using BlazingStory.Internals.Components.SideBar;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Pages.Settings;
using BlazingStory.Internals.Services.Command;
using BlazingStory.Test._Fixtures;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Pages.Settings;

internal class SettingsTabTest
{
    private class TestTab1 : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "Content of tab 1.");
    }

    private class TestTab2 : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "Content of tab 2.");
    }

    private class ThrowingTab : ComponentBase
    {
        protected override void OnInitialized() => throw new InvalidOperationException("Broken tab.");
    }

    private class TestAddon : IAddon
    {
        public void Initialize(IAddonBuilder builder) => builder.AddSettingsTab<TestTab1>(order: 0, "tab1", "Tab 1");
    }

    private static ValueTask<IJSObjectReference> CreateJSObject()
    {
        var jsObject = Substitute.For<IJSObjectReference>();
        jsObject.InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        return ValueTask.FromResult(jsObject);
    }

    private static TestHost CreateHost()
    {
        var host = new TestHost(services => services.AddScoped<AddonManager>().AddHotKeys2().AddScoped<CommandService>());
        var jsRuntime = host.Services.GetRequiredService<IJSRuntime>();
        jsRuntime.InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        host.BunitContext.Services.AddScoped(_ => jsRuntime);

        // Register the tabs in the opposite order of the "order" argument.
        IAddonBuilder addons = host.Services.GetRequiredService<AddonManager>();
        addons.AddSettingsTab<ThrowingTab>(order: 300, "broken", "Broken tab");
        addons.AddSettingsTab<TestTab2>(order: 200, "tab2", "Tab 2");
        addons.AddSettingsTab<TestTab1>(order: 100, "tab1", "Tab 1");

        host.BunitContext.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
        host.BunitContext.RenderTree.Add<CascadingValue<BlazingStoryApp>>(p => p.Add(p => p.Value, new BlazingStoryApp()));
        return host;
    }

    private static IRenderedComponent<CascadingValue<QueryRouteData>> RenderSettingsPage(TestHost host, string tabName)
    {
        return host.BunitContext.Render<CascadingValue<QueryRouteData>>(p => p
            .Add(x => x.Value, new QueryRouteData("settings", tabName))
            .AddChildContent<SettingsPage>());
    }

    [Test]
    public async Task SettingsPage_ShowsAddonTabsAfterBuiltInTabs_Test()
    {
        // Given
        await using var host = CreateHost();

        // When
        var cut = RenderSettingsPage(host, "tab2");

        // Then
        cut.FindAll(".tab-button").Select(tab => tab.TextContent.Trim()).Is("About", "Release notes", "Keyboard shortcuts", "Tab 1", "Tab 2", "Broken tab");
        cut.FindAll(".tab-button.active").Select(tab => tab.TextContent.Trim()).Is("Tab 2");
        cut.Find(".settings-page-panel").TextContent.Trim().Is("Content of tab 2.");
    }

    [Test]
    public async Task SettingsPage_ClickAddonTab_NavigatesToIt_Test()
    {
        // Given
        await using var host = CreateHost();
        var cut = RenderSettingsPage(host, "tab2");

        // When
        cut.FindAll(".tab-button").Single(tab => tab.TextContent.Trim() == "Tab 1").Click();

        // Then
        host.Services.GetRequiredService<NavigationManager>().Uri.Is("http://localhost/?path=/settings/tab1");
    }

    [Test]
    public async Task SettingsPage_TabNameHasReservedCharacter_OpensTab_Test()
    {
        // Given
        await using var host = CreateHost();
        IAddonBuilder addons = host.Services.GetRequiredService<AddonManager>();
        addons.AddSettingsTab<TestTab1>(order: 400, "team&ops", "Team & Ops");
        var cut = RenderSettingsPage(host, "tab2");

        // When
        cut.FindAll(".tab-button").Single(tab => tab.TextContent.Trim() == "Team & Ops").Click();

        // Then
        var uri = new Uri(host.Services.GetRequiredService<NavigationManager>().Uri);
        cut.Render(p => p.Add(x => x.Value, new QueryRouteData(uri, queryName: "path")).AddChildContent<SettingsPage>());
        cut.FindAll(".tab-button.active").Select(tab => tab.TextContent.Trim()).Is("Team & Ops");
        cut.Find(".settings-page-panel").TextContent.Trim().Is("Content of tab 1.");
    }

    [Test]
    public async Task SettingsPage_TabThrows_OtherTabsStillWork_Test()
    {
        // Given
        await using var host = CreateHost();

        // When
        var cut = RenderSettingsPage(host, "broken");

        // Then
        cut.Find(".settings-page-panel").TextContent.Trim().Is("This page stopped because of an error.");

        // When
        cut.Render(p => p.Add(x => x.Value, new QueryRouteData("settings", "tab1")).AddChildContent<SettingsPage>());

        // Then
        cut.Find(".settings-page-panel").TextContent.Trim().Is("Content of tab 1.");
    }

    [Test]
    public async Task SettingsMenu_ShowsAddonItemsAfterBuiltInItems_Test()
    {
        // Given
        await using var host = CreateHost();
        (CommandType, Command)[] commands = [
            (CommandType.AboutYourBlazingStory, new("About your Blazing Story")),
            (CommandType.ReleaseNotes, new("Release notes")),
            (CommandType.KeyboardShortcuts, new("Keyboard shortcuts")),
            (CommandType.SideBarVisible, new("Show sidebar")),
            (CommandType.Documentation, new("Documentation"))];
        await host.Services.GetRequiredService<CommandService>().Commands.EnsureInitializedAsync(() => commands);
        var cut = host.BunitContext.Render<SettingsMenu>();

        // When
        cut.Find(".popup-menu-trigger-content").Click();

        // Then: the items of the addons are in the first group, before the first divider.
        cut.WaitForElement(".popup-menu-body").Children.Select(item => item.QuerySelector(".command-title")?.TextContent ?? "(divider)").Is(
            "About your Blazing Story", "Release notes", "Keyboard shortcuts", "Tab 1", "Tab 2", "Broken tab",
            "(divider)",
            "Show sidebar",
            "(divider)",
            "Documentation");
        var addonItem = cut.FindAll(".command-menu-item").Single(item => item.TextContent.Trim() == "Tab 2");
        addonItem.QuerySelectorAll("svg").Length.Is(0);

        // When
        addonItem.Click();

        // Then
        host.Services.GetRequiredService<NavigationManager>().Uri.Is("http://localhost/?path=/settings/tab2");
        cut.WaitForState(() => cut.FindAll(".popup-menu-body").Count == 0);
    }

    [Test]
    public async Task BlazingStoryApp_InitializesAddonsInAppServices_Test()
    {
        // Given
        await using var ctx = new BunitContext();
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime.InvokeAsync<IJSObjectReference>(default!, default).ReturnsForAnyArgs(_ => CreateJSObject());
        ctx.Services.AddScoped(_ => jsRuntime);
        ctx.ComponentFactories.AddStub<Router>();
        ctx.Services.AddTransient<IAddon, TestAddon>();
        AddonManager? addonManager = null;

        // When
        ctx.Render<BlazingStoryApp>(p => p
            .Add(x => x.Assemblies, [])
            .Add(x => x.OnInitialize, builder => builder.Services.AddScoped(_ => addonManager = new AddonManager())));

        // Then
        addonManager.IsNotNull();
        addonManager!.GetSettingsTabs().Select(tab => tab.Name).Is("tab1");
    }
}
