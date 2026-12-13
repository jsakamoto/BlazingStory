using System.Text.Json;
using BlazingStory.E2E.Test.Shared;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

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
        var webRootPath = await testFixtureSpace.PublishBlazorWasmAppAsync();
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
        var entries = storyIndex.RootElement.GetProperty("entries");
        var entry = entries.GetProperty("components-button--default");
        entry.GetProperty("id").GetString().Is("components-button--default");
        entry.GetProperty("title").GetString().Is("Components/Button");
        entry.GetProperty("name").GetString().Is("Default");
        entry.GetProperty("type").GetString().Is("story");

        // The tags must survive the trimming, in the same "tags" array as Storybook's index.json.
        static string[] GetTags(JsonElement entry) => [.. entry.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString() ?? "")];
        GetTags(entry).Is("beta");
        GetTags(entries.GetProperty("components-button--counter")).Is("new");
        GetTags(entries.GetProperty("components-button--docs")).Is("beta");

        // The [Obsolete] attribute of a component must also survive the trimming, for the automatic "deprecated" tag.
        GetTags(entries.GetProperty("components-legacylabel--default")).Is("deprecated");
        GetTags(entries.GetProperty("components-legacylabel--docs")).Is("deprecated");
    }
}
