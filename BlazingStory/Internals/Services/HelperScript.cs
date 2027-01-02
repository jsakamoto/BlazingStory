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

    /// <summary>Copies the text to the clipboard. Returns false when the browser rejects it, such as on a plain HTTP page or without the permission.</summary>
    internal async ValueTask<bool> TryCopyTextToClipboardAsync(string text)
    {
        try { await this.InvokeVoidAsync("copyTextToClipboard", text); return true; }
        catch (JSException) { return false; }
    }

    internal ValueTask SetupKeyDownReceiverAsync() => this.InvokeVoidAsync("setupMessageReceiverFromIFrame");

    internal ValueTask ResetScrollTopAsync(ElementReference element) => this.InvokeVoidAsync("resetScrollTop", element);

    public ValueTask DisposeAsync() => this._JSModule.DisposeAsync();
}
