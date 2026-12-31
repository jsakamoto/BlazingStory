using BlazingStory.Internals.Components.Layouts;
using BlazingStory.Internals.Pages.Docs;
using BlazingStory.Test._Fixtures;
using BlazingStory.Test.Shared._Fixtures.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;
using RazorClassLib1.Components.Button;

namespace BlazingStory.Test.Internals.Pages.Docs;

internal class StoryPreviewTest
{
    private static BunitContext CreateContext()
    {
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime
            .InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>())
            .Returns(_ => new ValueTask<IJSObjectReference>(Substitute.For<IJSObjectReference>()));

        var ctx = new BunitContext();
        ctx.Services.AddScoped(_ => jsRuntime);
        ctx.ComponentFactories.AddStub<PooledIFrame>();
        ctx.ComponentFactories.AddStub<CodeView>();
        return ctx;
    }

    [Test]
    public void Render_ToolbarEnabled_ShowsOpenCanvasInNewTabButton_Test()
    {
        // Given
        using var ctx = CreateContext();
        var story = TestHelper.CreateStory<Button>(title: "Examples/Button", name: "Primary");

        // When
        var cut = ctx.Render<StoryPreview>(parameters => parameters
            .Add(p => p.Story, story)
            .Add(p => p.EnableZoom, true));

        // Then
        // BasicButton renders a <button>, not an <a>, when its Href is empty.
        var link = cut.Find("a[title='Open canvas in new tab']");
        link.GetAttribute("href").Is("./iframe.html?viewMode=story&id=examples-button--primary&args=&globals=");
        link.GetAttribute("target").Is("_blank");
    }

    [Test]
    public async Task Render_ArgsUpdated_OpenCanvasInNewTabButtonLinksToUpdatedArgs_Test()
    {
        // Given
        using var ctx = CreateContext();
        var story = TestHelper.CreateStory<Button>(title: "Examples/Button", name: "Primary");
        var cut = ctx.Render<StoryPreview>(parameters => parameters
            .Add(p => p.Story, story)
            .Add(p => p.EnableZoom, true));

        // When
        await story.Context.AddOrUpdateArgumentAsync("Text", "Hello");
        cut.Render(parameters => parameters
            .Add(p => p.Story, story)
            .Add(p => p.EnableZoom, true));

        // Then
        // The button reads the URL from the PreviewFrame through @ref, so it must not lag one render behind.
        var link = cut.Find("a[title='Open canvas in new tab']");
        link.GetAttribute("href").Is("./iframe.html?viewMode=story&id=examples-button--primary&args=Text:Hello&globals=");
    }

    [Test]
    public async Task Render_RenderFragmentArgWithComponentThatInjectsService_Test()
    {
        // Given: NavLink injects NavigationManager.
        using var ctx = CreateContext();
        var story = TestHelper.CreateStory<SampleComponent>(title: "Examples/Sample", name: "Default");
        RenderFragment childContent = builder =>
        {
            builder.OpenComponent<NavLink>(0);
            builder.CloseComponent();
        };
        await story.Context.AddOrUpdateArgumentAsync(nameof(SampleComponent.ChildContent), childContent);

        // When
        var cut = ctx.Render<StoryPreview>(parameters => parameters
            .Add(p => p.Story, story)
            .Add(p => p.EnableZoom, true));

        // Then: the URL has "<a></a>". (issue #177)
        var link = cut.Find("a[title='Open canvas in new tab']");
        link.GetAttribute("href").Is("./iframe.html?viewMode=story&id=examples-sample--default&args=ChildContent:%253Ca%253E%253C%252Fa%253E&globals=");
    }

    [Test]
    public void Render_ToolbarDisabled_DoesNotShowOpenCanvasInNewTabButton_Test()
    {
        // Given
        using var ctx = CreateContext();
        var story = TestHelper.CreateStory<Button>();

        // When
        var cut = ctx.Render<StoryPreview>(parameters => parameters
            .Add(p => p.Story, story)
            .Add(p => p.EnableZoom, false));

        // Then
        cut.FindAll("[title='Open canvas in new tab']").Count.Is(0);
    }
}
