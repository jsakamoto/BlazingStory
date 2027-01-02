using BlazingStory.Internals.Utils;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Toolbelt.Blazor.HotKeys2;

namespace BlazingStory.Internals.Services.Command;

internal class CommandService : IAsyncDisposable
{
    private string CommandStateKeyName => this.GetType().Name + "." + nameof(this.Commands);

    internal readonly CommandSet<CommandType> Commands;

    public CommandService(HotKeys hotKeys, IJSRuntime jsRuntime, ILogger<CommandService> logger)
    {
        this.Commands = new CommandSet<CommandType>(this.CommandStateKeyName, hotKeys, jsRuntime, logger);
    }

    public Command this[CommandType type] => this.Commands[type];

    public IDisposable Subscribe(CommandType type, Action callBack) => this[type].Subscribe(callBack);

    public IDisposable Subscribe(CommandType type, ValueTaskCallback callBack) => this[type].Subscribe(callBack);

    public async ValueTask DisposeAsync()
    {
        await this.Commands.DisposeAsync();
    }
}
