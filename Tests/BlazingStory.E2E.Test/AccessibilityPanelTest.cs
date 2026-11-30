using BlazingStory.E2E.Test._Fixtures;
using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class AccessibilityPanelTest
{
    private TestFixtureSpace _TestFixtureSpace = default!;

    private WebApplication _Server = default!;

    private IPlaywright _Playwright = default!;

    private IBrowser _Browser = default!;

    private string _ListenUrl = "";

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // It downloads the browser only when it is not installed yet.
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        exitCode.Is(0);

        this._TestFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework: 11, sdkVersion: 11, allowPrerelease: false, "BlazingStoryApp3");
        var webRootPath = await this._TestFixtureSpace.PublishBlazorWasmAppAsync();
        this._ListenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        this._Server = await StaticFileServer.StartAsync(webRootPath, this._ListenUrl);

        this._Playwright = await Playwright.CreateAsync();
        this._Browser = await this._Playwright.Chromium.LaunchAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (this._Browser is not null) await this._Browser.DisposeAsync();
        this._Playwright?.Dispose();
        if (this._Server is not null) await this._Server.DisposeAsync();
        this._TestFixtureSpace?.Dispose();
    }

    // The data table story makes an axe result of about 776,000 bytes, over the 512,000 bytes default limit of IJSStreamReference.OpenReadStreamAsync() (issue #159).
    [TestCase("components-button--default")]
    [TestCase("components-datatable--default")]
    public async Task ShowAxeResults_Test(string storyId)
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/{storyId}");

        // Then
        try { await page.Locator(".a11y-panel .axe-result-view").First.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The Accessibility panel showed no axe results. The browser output is:\n" + string.Join('\n', browserLogs)); }
    }
}
