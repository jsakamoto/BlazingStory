using BlazingStory.Internals.Utils;
using BlazingStory.ToolKit.Icons;
using Microsoft.AspNetCore.Components;

namespace BlazingStory.Internals.Services.Command;

public class Command
{
    public HotKeyCombo? HotKey { get => this._HotKey; set { if (this._HotKey == value) return; this._HotKey = value; this.StateChanged?.Invoke(this, EventArgs.Empty); } }

    public bool? Flag { get => this._Flag; set { if (this._Flag == value) return; this._Flag = value; this.StateChanged?.Invoke(this, EventArgs.Empty); } }

    internal readonly string? Title;

    internal readonly SvgIconType? Icon;

    internal readonly string? LinkUrl;

    private HotKeyCombo? _HotKey;

    private readonly HotKeyCombo? _DefaultHotKey;

    private bool? _Flag;

    private readonly Dictionary<Guid, ValueTaskCallback> _Subscribers = [];

    internal event EventHandler? StateChanged;

    internal Command(string? title = null, bool? flag = null) : this(default, title, flag) { }

    public Command(HotKeyCombo? hotKey, string? title = null, bool? flag = null, string? linkUrl = null, SvgIconType? icon = null)
    {
        this._HotKey = hotKey;
        this._DefaultHotKey = hotKey;
        this.Title = title;
        this.LinkUrl = linkUrl;
        this._Flag = flag;
        this.Icon = icon;
    }

    /// <summary>Returns the key name of the hot key, like "⌃ ⇧ F1".</summary>
    internal string GetHotKeyName() => this._HotKey?.ToString() ?? string.Empty;

    /// <summary>Returns the title text of the command, like "Command [⌃ ⇧ F1]".</summary>
    internal string? GetTitleText() => string.IsNullOrEmpty(this.GetHotKeyName()) ? this.Title : $"{this.Title} [{this.GetHotKeyName()}]";

    internal IDisposable Subscribe(Action callBack) => this.Subscribe(callBack.Target, () => { callBack(); return ValueTask.CompletedTask; });

    internal IDisposable Subscribe(ValueTaskCallback callBack) => this.Subscribe(callBack.Target, callBack);

    private Disposer Subscribe(object? subscriber, ValueTaskCallback callBack)
    {
        var key = Guid.NewGuid();
        this._Subscribers.Add(key, async () =>
        {
            await callBack();
            // Re-render the component that has the callback, as an event handler of Blazor does.
            if (subscriber is IHandleEvent handleEvent) await handleEvent.HandleEventAsync(EventCallbackWorkItem.Empty, null);
        });
        return new Disposer(() => this._Subscribers.Remove(key));
    }

    internal async ValueTask InvokeAsync()
    {
        var tasks = this._Subscribers.Values.Select(callBack => callBack()).ToArray();
        foreach (var task in tasks) { await task; }
    }

    internal void ToggleFlag()
    {
        this.Flag = !this.Flag;
    }

    internal void ResetHotKey() => this.HotKey = this._DefaultHotKey;
}
