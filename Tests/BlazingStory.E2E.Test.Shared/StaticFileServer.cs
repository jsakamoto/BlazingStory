using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace BlazingStory.E2E.Test.Shared;

/// <summary>
/// Provides a web server that serves the published files of a Blazor WebAssembly app.
/// </summary>
public static class StaticFileServer
{
    /// <summary>
    /// Starts a web server that serves the static files in the specified folder, with the index.html of a folder for the folder URL, and returns the root index.html for any other path.
    /// </summary>
    public static async ValueTask<WebApplication> StartAsync(string webRootPath, string listenUrl)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { WebRootPath = webRootPath });
        builder.WebHost.UseUrls(listenUrl);
        builder.Logging.ClearProviders();

        var app = builder.Build();
        // Serves index.html for a folder URL such as "/storybook/", as GitHub Pages does, for an app under a subpath.
        app.UseDefaultFiles();
        // Blazor WebAssembly loads files such as .dat that have no registered content type.
        app.UseStaticFiles(new StaticFileOptions { ServeUnknownFileTypes = true });
        // Routing must come after the static files, or the fallback endpoint below takes a folder URL first.
        app.UseRouting();
        app.MapFallbackToFile("index.html");
        await app.StartAsync();
        return app;
    }
}
