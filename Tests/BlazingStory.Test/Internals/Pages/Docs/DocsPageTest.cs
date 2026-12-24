using BlazingStory.Addons;
using BlazingStory.Addons.Internals;
using BlazingStory.Components;
using BlazingStory.Internals.Components.Layouts;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Pages.Docs;
using BlazingStory.Internals.Services;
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

namespace BlazingStory.Test.Internals.Pages.Docs;

internal class DocsPageTest
{
    private class ThrowingPanel : ComponentBase
    {
        protected override void OnInitialized() => throw new InvalidOperationException("Broken panel.");
    }

    private class WorkingPanel : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, "Working panel.");
    }

    [Test]
    public async Task Render_PanelThrows_OnlyThatPanelStops_Test()
    {
        // Given
        await using var host = new TestHost(services =>
        {
            services.AddScoped<CommandService>();
            services.AddHotKeys2();
            services.AddScoped<AddonManager>();
        });
        IAddonBuilder addons = host.Services.GetRequiredService<AddonManager>();
        addons.AddPanel<ThrowingPanel>(order: 0, _ => true);
        addons.AddPanel<WorkingPanel>(order: 1, _ => true);
        await host.Services.GetRequiredService<CommandService>().Commands.EnsureInitializedAsync(
            () => Enum.GetValues<CommandType>().Select(type => (type, new Command(type.ToString()))));
        var storiesStore = new StoriesStore();
        foreach (var container in TestHelper.GetExampleStories1(host.Services)) storiesStore.RegisterStoryContainer(container);

        var ctx = host.BunitContext;
        var jsRuntime = host.Services.GetRequiredService<IJSRuntime>();
        jsRuntime
            .InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>())
            .Returns(_ => new ValueTask<IJSObjectReference>(Substitute.For<IJSObjectReference>()));
        ctx.Services.AddScoped(_ => jsRuntime);
        ctx.ComponentFactories.AddStub<PooledIFrame>();
        ctx.ComponentFactories.AddStub<CodeView>();

        // When
        var cut = ctx.Render<DocsPage>(parameters => parameters
            .AddCascadingValue(storiesStore)
            .AddCascadingValue(new QueryRouteData("docs", "examples-button--docs"))
            .AddCascadingValue<IServiceProvider>(host.Services)
            .AddCascadingValue(new BlazingStoryApp()));

        // Then
        cut.Markup.Contains("This panel stopped because of an error.").IsTrue();
        cut.Markup.Contains("Working panel.").IsTrue();
        cut.FindAll("h3").Count.Is(2);
    }
}
