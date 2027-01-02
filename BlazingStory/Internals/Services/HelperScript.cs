using BlazingStory.Internals.Utils;
using BlazingStory.ToolKit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazingStory.Internals.Services;

internal class HelperScript : IAsyncDisposable
{
    private readonly JSModule _JSModule;

    public HelperScript(IJSRuntime jSRuntime)
    {
        this._JSModule = JSModuleFactory.Create(() => jSRuntime, "js/helper.min.js");
    }

    internal ValueTask InvokeVoidAsync(string id, params object?[]? args) => this._JSModule.InvokeVoidAsync(id, args);

    internal ValueTask CopyTextToClipboardAsync(string text) => this.InvokeVoidAsync("copyTextToClipboard", text);

    internal ValueTask SetupKeyDownReceiverAsync() => this.InvokeVoidAsync("setupMessageReceiverFromIFrame");

    internal ValueTask ResetScrollTopAsync(ElementReference element) => this.InvokeVoidAsync("resetScrollTop", element);

    public ValueTask DisposeAsync() => this._JSModule.DisposeAsync();
}
