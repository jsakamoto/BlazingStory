using BlazingStory.E2E.Test._Fixtures;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class BuiltInLayoutTest
{
    private IPlaywright _Playwright = default!;

    private IBrowser _Browser = default!;

    private string _ListenUrl = "";

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // It downloads the browser only when it is not installed yet.
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        exitCode.Is(0);

        // Publishing trims the IL, which removed the constructors of the built-in layouts (issue #170).
        var app = await SharedPublishedApp.GetAsync("BlazingStoryApp3", targetFramework: 11, sdkVersion: 11);
        this._ListenUrl = app.ListenUrl;

        this._Playwright = await Playwright.CreateAsync();
        this._Browser = await this._Playwright.Chromium.LaunchAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (this._Browser is not null) await this._Browser.DisposeAsync();
        this._Playwright?.Dispose();
    }

    [TestCase("centered")]
    [TestCase("fullframe")]
    [TestCase("nomargin")]
    public async Task Story_with_BuiltInLayout_Test(string storyName)
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/components-builtinlayouts--{storyName}");

        // Then
        var button = page.FrameLocator("iframe").GetByRole(AriaRole.Button, new() { Name = "Click me: 0" });
        try { await button.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The story did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
    }
}
