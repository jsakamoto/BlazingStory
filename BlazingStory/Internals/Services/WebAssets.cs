using System.Diagnostics.CodeAnalysis;
using BlazingStory.ToolKit.JSInterop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.JSInterop;

namespace BlazingStory.Internals.Services;

internal class WebAssets
{
    private readonly IServiceProvider _Services;

    private IFileProvider? _FileProvider;

    public WebAssets(IServiceProvider services)
    {
        this._Services = services;
    }

    public ValueTask<string> GetStringAsync(string path)
    {
        if (!OperatingSystem.IsBrowser()) return this.GetStringOnServerAsync(path);
        return this.GetStringOnWebAssemblyAsync(path);
    }

    private async ValueTask<string> GetStringOnWebAssemblyAsync(string path)
    {
        var httpClient = this._Services.GetRequiredService<HttpClient>();
        var jsRuntime = this._Services.GetRequiredService<IJSRuntime>();
        var updateToken = jsRuntime.GetUpdateToken(VersionInfo.GetEscapedVersionText());
        return await httpClient.GetStringAsync(path + updateToken);
    }

    private async ValueTask<string> GetStringOnServerAsync(string path)
    {
        using var fileReader = new StreamReader(this.GetFileProvider().GetFileInfo(path).CreateReadStream());
        return await fileReader.ReadToEndAsync();
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026")]
    [UnconditionalSuppressMessage("Trimming", "IL2075")]
    private IFileProvider GetFileProvider()
    {
        if (this._FileProvider is not null) return this._FileProvider;

        var hostingAbstractions = AppDomain.CurrentDomain.GetAssemblies().First(asm => asm.GetName().Name == "Microsoft.AspNetCore.Hosting.Abstractions");
        var typeOfIWebHostEnv = hostingAbstractions.GetType("Microsoft.AspNetCore.Hosting.IWebHostEnvironment")!;
        var webHostEnv = this._Services.GetRequiredService<GlobalServiceProvider>().GetService(typeOfIWebHostEnv);
        return this._FileProvider = (IFileProvider)typeOfIWebHostEnv.GetProperty("WebRootFileProvider")!.GetValue(webHostEnv)!;
    }
}
