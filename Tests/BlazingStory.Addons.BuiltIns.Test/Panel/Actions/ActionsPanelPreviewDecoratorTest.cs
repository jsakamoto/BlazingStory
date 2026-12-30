using BlazingStory.Addons.BuiltIns.Panel.Actions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace BlazingStory.Addons.BuiltIns.Test.Panel.Actions;

public class ActionsPanelPreviewDecoratorTest
{
    [Test]
    public void CreateMonitorCallback_IsAcceptedAsHandlerOfCustomEvent_Test()
    {
        // Given
        using var ctx = new BunitContext();
        var decorator = new ActionsPanelPreviewDecorator();

        // When
        var callback = decorator.CreateMonitorCallback<MouseEventArgs>("OnClick");
        var element = ctx.Render(builder =>
        {
            builder.OpenElement(0, "my-element");
            builder.AddAttribute(1, "onmyevent", callback);
            builder.CloseElement();
        }).Find("my-element");

        // Then
        // Blazor resolves the event args type of a custom event (registered by "Blazor.registerCustomEventType")
        // from the parameters of the handler's method, and it rejects a method that has more than one parameter.
        var eventHandlerId = ulong.Parse(element.GetAttribute("blazor:onmyevent")!);
#pragma warning disable BL0006
        ctx.Renderer.GetEventArgsType(eventHandlerId).Is(typeof(MouseEventArgs));
#pragma warning restore BL0006
    }
}
