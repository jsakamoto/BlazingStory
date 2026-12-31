using BlazingStory.Abstractions;
using BlazingStory.Addons.BuiltIns.Panel.Actions;
using BlazingStory.Internals.Models;
using BlazingStory.Test.Shared._Fixtures;
using BlazingStory.Types;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Actions;

public class ActionsPanelPreviewDecoratorTest
{
    private class SampleButton : ComponentBase
    {
        [Parameter]
        public EventCallback<MouseEventArgs> OnClick { get; set; }

        [Parameter]
        public EventCallback OnClose { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "my-element");
            builder.AddAttribute(1, "onmyevent", this.OnClick);
            builder.CloseElement();
            builder.OpenElement(2, "button");
            builder.AddAttribute(3, "onclick", this.OnClose);
            builder.CloseElement();
        }
    }

    [Test]
    public async Task EventsOfComponentInStory_AreSentToActionsPanel_Test()
    {
        // Given: the decorator sets its handlers to the event callback parameters of the component in the story.
        using var ctx = new BunitContext();
        var module = Substitute.For<IJSObjectReference>();
        var jsRuntime = Substitute.For<IJSRuntime>();
        jsRuntime.InvokeAsync<IJSObjectReference>("import", Arg.Any<object?[]?>()).Returns(module);
        ctx.Services.AddSingleton(jsRuntime);

        var parameters = typeof(SampleButton).GetProperties().Select(p => new ComponentParameter(typeof(SampleButton), p, XmlDocComment.Dummy));
        var story = Substitute.For<IStory>();
        story.Context.Returns(new StoryContext(parameters.ToArray()));
        ctx.Render<ActionsPanelPreviewDecorator>(ps => ps.AddCascadingValue("Story", story));

        var component = ctx.Render(builder =>
        {
            builder.OpenComponent<SampleButton>(0);
            builder.AddMultipleAttributes(1, story.Context.Args!);
            builder.CloseComponent();
        });

        // Blazor does this check before it dispatches a custom event in a browser, but bUnit skips it. (issue #136)
        var eventHandlerId = ulong.Parse(component.Find("my-element").GetAttribute("blazor:onmyevent")!);
#pragma warning disable BL0006
        ctx.Renderer.GetEventArgsType(eventHandlerId).Is(typeof(MouseEventArgs));
#pragma warning restore BL0006

        // When: the events occur in the component.
        await component.Find("my-element").TriggerEventAsync("onmyevent", new MouseEventArgs { ClientX = 12 });
        await component.Find("button").TriggerEventAsync("onclick", new MouseEventArgs());

        // Then: they reach the JavaScript function.
        var calls = module.ReceivedCalls().Select(c => (object?[])c.GetArguments()[1]!).ToArray();
        calls.Length.Is(2);
        calls[0][0].Is("OnClick");
        ((string)calls[0][1]!).Contains("\"ClientX\":12").IsTrue();
        calls[1].Is("OnClose", "void");
    }
}
