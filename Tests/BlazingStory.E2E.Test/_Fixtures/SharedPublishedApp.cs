using System.Collections.Concurrent;
using BlazingStory.E2E.Test.Shared;
using Microsoft.AspNetCore.Builder;

namespace BlazingStory.E2E.Test._Fixtures;

/// <summary>
/// A fixture app that is published as Blazor WebAssembly and served once, then shared by every test class that asks for the same app.
/// </summary>
internal sealed class SharedPublishedApp : IAsyncDisposable
{
    private static readonly ConcurrentDictionary<string, Lazy<Task<SharedPublishedApp>>> _Apps = new();

    /// <summary>Gets the URL that the published app listens on.</summary>
    internal string ListenUrl { get; }

    private readonly TestFixtureSpace _TestFixtureSpace;

    private readonly WebApplication _Server;

    private SharedPublishedApp(TestFixtureSpace testFixtureSpace, WebApplication server, string listenUrl)
    {
        this._TestFixtureSpace = testFixtureSpace;
        this._Server = server;
        this.ListenUrl = listenUrl;
    }

    /// <summary>
    /// Publishes and serves the fixture app on the first call, and returns the same instance on later calls with the same arguments.
    /// </summary>
    internal static Task<SharedPublishedApp> GetAsync(string projectName, int targetFramework, int sdkVersion)
    {
        var key = $"{projectName}/net{targetFramework}/sdk{sdkVersion}";
        return _Apps.GetOrAdd(key, _ => new(() => PublishAsync(projectName, targetFramework, sdkVersion))).Value;
    }

    private static async Task<SharedPublishedApp> PublishAsync(string projectName, int targetFramework, int sdkVersion)
    {
        var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease: false, projectName);
        var webRootPath = await testFixtureSpace.PublishBlazorWasmAppAsync();
        var listenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        var server = await StaticFileServer.StartAsync(webRootPath, listenUrl);
        return new(testFixtureSpace, server, listenUrl);
    }

    /// <summary>Stops the servers and deletes the working folders of all the shared apps.</summary>
    internal static async Task DisposeAllAsync()
    {
        foreach (var app in _Apps.Values.Where(lazy => lazy.IsValueCreated && lazy.Value.IsCompletedSuccessfully))
            await app.Value.Result.DisposeAsync();
        _Apps.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        await this._Server.DisposeAsync();
        this._TestFixtureSpace.Dispose();
    }
}
