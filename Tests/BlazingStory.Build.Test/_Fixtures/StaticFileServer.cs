using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace BlazingStory.Build.Test._Fixtures;

/// <summary>
/// Provides a web server that serves the published files of a Blazor WebAssembly app.
/// </summary>
internal static class StaticFileServer
{
    /// <summary>
    /// Starts a web server that serves the static files in the specified folder, and returns index.html for any other path.
    /// </summary>
    internal static async ValueTask<WebApplication> StartAsync(string webRootPath, string listenUrl)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { WebRootPath = webRootPath });
        builder.WebHost.UseUrls(listenUrl);
        builder.Logging.ClearProviders();

        var app = builder.Build();
        // Blazor WebAssembly loads files such as .dat that have no registered content type.
        app.UseStaticFiles(new StaticFileOptions { ServeUnknownFileTypes = true });
        app.MapFallbackToFile("index.html");
        await app.StartAsync();
        return app;
    }
}
