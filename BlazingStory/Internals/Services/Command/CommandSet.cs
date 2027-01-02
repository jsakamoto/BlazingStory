using System.Collections;
using BlazingStory.ToolKit.Extensions;
using BlazingStory.ToolKit.JSInterop;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Toolbelt.Blazor.HotKeys2;

namespace BlazingStory.Internals.Services.Command;

internal class CommandSet<TKey> : IAsyncDisposable, IEnumerable<(TKey Type, Command Command)>
    where TKey : struct, Enum
{
    private readonly string _StorageKey;

    private readonly HotKeys _HotKeys;

    private readonly IJSRuntime _JSRuntime;

    private readonly ILogger _Logger;

    private readonly List<(TKey Type, Command Command)> _Commands = [];

    private bool _Initialized = false;

    private HotKeysContext? _HotKeysContext;

    public Command this[TKey type] => this._Commands.First(item => item.Type.Equals(type)).Command;

    internal CommandSet(string storageKey, HotKeys hotKeys, IJSRuntime jsRuntime, ILogger logger)
    {
        this._StorageKey = storageKey;
        this._HotKeys = hotKeys;
        this._JSRuntime = jsRuntime;
        this._Logger = logger;
    }

    internal async ValueTask EnsureInitializedAsync(Func<IEnumerable<(TKey Type, Command Command)>> getCommandEntries)
    {
        if (this._Initialized) return;
        this._Initialized = true;

        var commandStates = await this._JSRuntime.LoadObjectFromLocalStorageAsync(this._StorageKey, new Dictionary<TKey, CommandState>());
        foreach (var (type, command) in getCommandEntries())
        {
            if (commandStates.TryGetValue(type, out var state)) state.Apply(command);
            command.StateChanged += this.Command_StateChanged;
            this._Commands.Add((type, command));
        }

        await this.ConfigureHotKeys();
    }

    private void Command_StateChanged(object? sender, EventArgs e)
    {
        var commandStates = this._Commands.ToDictionary(item => item.Type, item => new CommandState(item.Command));
        this._JSRuntime
            .SaveObjectToLocalStorageAsync(this._StorageKey, commandStates)
            .AndLogException(this._Logger);
        this.ConfigureHotKeys()
            .AndLogException(this._Logger);
    }

    private async ValueTask ConfigureHotKeys()
    {
        var previousHotKeysContext = this._HotKeysContext;
        this._HotKeysContext = this._HotKeys.CreateContext();
        foreach (var (type, command) in this)
        {
            if (command.HotKey != null) this._HotKeysContext.Add(command.HotKey.Modifiers, command.HotKey.Code, command.InvokeAsync);
        }
        if (previousHotKeysContext is not null) await previousHotKeysContext.DisposeAsync();
    }

    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();

    public IEnumerator<(TKey Type, Command Command)> GetEnumerator() => this._Commands.GetEnumerator();

    public async ValueTask DisposeAsync()
    {
        foreach (var (_, command) in this._Commands) command.StateChanged -= this.Command_StateChanged;
        if (this._HotKeysContext is not null) await this._HotKeysContext.DisposeAsync();
    }
}
