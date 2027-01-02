using BlazingStory.Internals.Services;
using Microsoft.AspNetCore.Components;
using Toolbelt.Blazor.HotKeys2;

namespace BlazingStory.Test.Internals.Services.Command;

public class CommandTest
{
    [Test]
    public void GetTitleText_with_Hotkey_Test()
    {
        var command = new BlazingStory.Internals.Services.Command.Command(new HotKeyCombo(ModCode.Ctrl, Code.Num0), "Lorem ipsum");
        command.GetTitleText().Is("Lorem ipsum [⌃ 0]");
    }

    [Test]
    public void GetTitleText_without_Hotkey_Test()
    {
        var command = new BlazingStory.Internals.Services.Command.Command("Diam sadipscing");
        command.GetTitleText().Is("Diam sadipscing");
    }

    private class Subscriber : IHandleEvent
    {
        public readonly List<string> Log = [];

        public void OnCommand() => this.Log.Add("sync");

        public async ValueTask OnCommandAsync() { await Task.Yield(); this.Log.Add("async"); }

        public Task HandleEventAsync(EventCallbackWorkItem item, object? arg) { this.Log.Add("render"); return Task.CompletedTask; }
    }

    [Test]
    public async Task Subscribe_RerendersSubscriberAfterCallback_Test()
    {
        // Given
        var command = new BlazingStory.Internals.Services.Command.Command("Test");
        var subscriber = new Subscriber();

        // When / Then
        using (command.Subscribe(subscriber.OnCommand)) await command.InvokeAsync();
        subscriber.Log.Is("sync", "render");

        using (command.Subscribe(subscriber.OnCommandAsync)) await command.InvokeAsync();
        subscriber.Log.Is("sync", "render", "async", "render");

        // The subscriptions are disposed.
        await command.InvokeAsync();
        subscriber.Log.Count.Is(4);
    }
}
