using System.Text.Json;
using BlazingStory.Build.Test._Fixtures;
using Microsoft.Playwright;
using Toolbelt.Diagnostics;

namespace BlazingStory.Build.Test;

internal class StoryIndexAPITest
{
    // targetFramework, sdkVersion
    // Both use SDK 11, because the fixture app builds the BlazingStory project, which also targets net11.0.
    public static IEnumerable<object[]> TestCases { get; } = [
        [10, 11],
        [11, 11],
    ];

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        // It downloads the browser only when it is not installed yet.
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        exitCode.Is(0);
    }

    [TestCaseSource(nameof(TestCases))]
    public async Task GetStoryIndex_on_PublishedBlazorWasm_Test(int targetFramework, int sdkVersion)
    {
        // Given: a Blazing Story app published as Blazor WebAssembly, which trims the IL.
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease: false, "BlazingStoryApp3");
        // The ApplyCompressionNegotiation task of SDK 11.0.100 sometimes fails with a duplicate key while building BlazingStory.csproj, so turn compression off.
        var artifactsPath = Path.Combine(testFixtureSpace.WorkDir, "artifacts");
        using var dotnetPublish = XProcess.Start("dotnet", $"publish -c Release -p:CompressionEnabled=false --artifacts-path \"{artifactsPath}\"", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnetPublish.WaitForExitAsync();
        dotnetPublish.ExitCode.Is(0, message: dotnetPublish.Output);

        var webRootPath = Path.Combine(artifactsPath, "publish", "BlazingStoryApp3", "release", "wwwroot");
        var listenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        await using var server = await StaticFileServer.StartAsync(webRootPath, listenUrl);

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        page.Response += (_, response) => { if (response.Status >= 400) browserLogs.Add($"[HTTP {response.Status}] {response.Url}"); };
        await page.GotoAsync(listenUrl);
        try { await page.WaitForFunctionAsync("() => typeof BlazingStory !== 'undefined'"); }
        catch (TimeoutException) { Assert.Fail("window.BlazingStory was not defined. The browser output is:\n" + string.Join('\n', browserLogs)); }

        // When
        // The promise of getStoryIndex() never settles when the .NET side fails to serialize the result, so race it with a timer.
        var storyIndexJson = await page.EvaluateAsync<string?>("""
            () => Promise.race([
                BlazingStory.getStoryIndex().then(storyIndex => JSON.stringify(storyIndex)),
                new Promise(resolve => setTimeout(() => resolve(null), 10000))
            ])
            """);

        // Then
        storyIndexJson.IsNotNull(message: "getStoryIndex() did not resolve within 10 seconds. The browser output is:\n" + string.Join('\n', browserLogs));
        using var storyIndex = JsonDocument.Parse(storyIndexJson);
        var entry = storyIndex.RootElement.GetProperty("entries").GetProperty("components-button--default");
        entry.GetProperty("id").GetString().Is("components-button--default");
        entry.GetProperty("title").GetString().Is("Components/Button");
        entry.GetProperty("name").GetString().Is("Default");
        entry.GetProperty("type").GetString().Is("story");
    }
}
