using BlazingStory.Abstractions;
using BlazingStory.Addons.Internals;
using BlazingStory.Components;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Pages.Canvas;
using BlazingStory.Internals.Services;
using BlazingStory.Test._Fixtures;
using BlazingStory.Test.Shared._Fixtures;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Pages.Canvas;

internal class CanvasFrameTest
{
    public class TestComponent : ComponentBase
    {
        [Parameter] public string? Text { get; set; } = "DefaultText";

        [Parameter] public string? Color { get; set; } = "DefaultColor";

        [Parameter] public int Number { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, $"{this.Text}/{this.Color}/{this.Number}");
    }

    // The same as <TestComponent Color="Red" @attributes="context.Args" /> in a story.
    private static readonly RenderFragment<IStoryContext> Template = context => builder =>
    {
        builder.OpenComponent<TestComponent>(0);
        builder.AddComponentParameter(1, nameof(TestComponent.Color), "Red");
        builder.AddMultipleAttributes(2, context.Args!);
        builder.CloseComponent();
    };

    /// <summary>Renders the preview of a story that has an initial value only for the "Number" parameter.</summary>
    private static (IRenderedComponent<CascadingValue<QueryRouteData>> Cut, StoryContext Context) RenderCanvasFrame(TestHost host)
    {
        var context = new StoryContext(ParameterExtractor.GetParametersFromComponentType(typeof(TestComponent), XmlDocComment.Dummy));
        context.InitArgument(nameof(TestComponent.Number), 1);
        var container = new StoryContainer(typeof(TestComponent), null, TestHelper.Descriptor("Examples/Test"), host.Services);
        container.RegisterStory("Default", context, null, null, Template, null);
        var storiesStore = new StoriesStore();
        storiesStore.RegisterStoryContainer(container);

        var cut = host.BunitContext.Render<CascadingValue<QueryRouteData>>(parameters => parameters
            .AddCascadingValue(storiesStore)
            .AddCascadingValue<IServiceProvider>(host.Services)
            .AddCascadingValue(new BlazingStoryApp())
            .Add(p => p.Value, new QueryRouteData("story", "examples-test--default"))
            .AddChildContent<CanvasFrame>());
        return (cut, context);
    }

    [Test]
    public async Task Reset_ClearsValueWithoutInitialValue_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddScoped<AddonManager>());
        var (cut, context) = RenderCanvasFrame(host);
        string GetText() => cut.Find(".preview-story-area").TextContent.Trim();
        GetText().Is("DefaultText/Red/1");

        // When
        await cut.InvokeAsync(async () =>
        {
            await context.AddOrUpdateArgumentAsync("Text", "Edited");
            await context.AddOrUpdateArgumentAsync("Color", "Blue");
            context.InvokeShouldRender();
        });

        // Then
        GetText().Is("Edited/Blue/1");

        // When
        await cut.InvokeAsync(async () =>
        {
            await context.ResetArgumentsAsync();
            context.InvokeShouldRender();
        });

        // Then: the component does not keep the edited values. (issue #180)
        GetText().Is("DefaultText/Red/1");
    }

    // A new instance loses the internal state of the component, so make one only when it is necessary.
    [Test]
    public async Task ComponentInstance_IsKept_WhenNoArgumentIsRemoved_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddScoped<AddonManager>());
        var (cut, context) = RenderCanvasFrame(host);
        var component = cut.FindComponent<TestComponent>().Instance;

        // When: edit the arguments.
        await cut.InvokeAsync(async () =>
        {
            await context.AddOrUpdateArgumentAsync("Number", 2);
            context.InvokeShouldRender();
        });

        // Then
        component.Number.Is(2);
        cut.FindComponent<TestComponent>().Instance.IsSameReferenceAs(component);

        // When: reset them. The edited argument has an initial value.
        await cut.InvokeAsync(async () =>
        {
            await context.ResetArgumentsAsync();
            context.InvokeShouldRender();
        });

        // Then
        component.Number.Is(1);
        cut.FindComponent<TestComponent>().Instance.IsSameReferenceAs(component);

        // When: add an argument.
        await cut.InvokeAsync(async () =>
        {
            await context.AddOrUpdateArgumentAsync("Text", "Edited");
            context.InvokeShouldRender();
        });

        // Then
        component.Text.Is("Edited");
        cut.FindComponent<TestComponent>().Instance.IsSameReferenceAs(component);
    }

    [Test]
    public async Task UnknownStory_AfterExistingStory_ShowsNothing_Test()
    {
        // Given
        await using var host = new TestHost(services => services.AddScoped<AddonManager>());
        var (cut, _) = RenderCanvasFrame(host);
        cut.FindAll(".preview-story-area").Count.Is(1);

        // When
        cut.Render(parameters => parameters.Add(p => p.Value, new QueryRouteData("story", "examples-test--unknown")).AddChildContent<CanvasFrame>());

        // Then
        cut.FindAll(".preview-story-area").Count.Is(0);
    }
}
