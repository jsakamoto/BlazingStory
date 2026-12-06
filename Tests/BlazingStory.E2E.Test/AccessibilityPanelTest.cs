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

    [Test]
    public async Task ShowAxeResults_PreviewFrameAppearsLate_Test()
    {
        // Given: the preview frame is put into the page only after IntersectionObserver reports it, which a hidden page does not do (issue #157).
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        await page.AddInitScriptAsync("""
            if (window === window.top) {
                const IntersectionObserverOriginal = window.IntersectionObserver;
                window.IntersectionObserver = class extends IntersectionObserverOriginal {
                    constructor(callback, options) {
                        super((entries, observer) => setTimeout(() => callback(entries, observer), Math.max(0, 7000 - performance.now())), options);
                    }
                };
            }
            """);

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/components-button--default");

        // Then
        try { await page.Locator(".a11y-panel .axe-result-view").First.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The Accessibility panel showed no axe results. The browser output is:\n" + string.Join('\n', browserLogs)); }
        (await page.Locator("#blazor-error-ui").IsVisibleAsync()).IsFalse(string.Join('\n', browserLogs));
    }

    [Test]
    public async Task DocsPage_DoesNotLoadAxe_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var axeRequests = new List<string>();
        page.Request += (_, request) => { if (request.Url.Contains("/axe.")) axeRequests.Add(request.Url); };

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/docs/components-button--docs");
        var previewFrames = page.Locator(".preview-frame iframe");
        await previewFrames.Nth(1).WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 });
        for (var i = 0; i < 2; i++)
        {
            await page.FrameLocator(".preview-frame iframe >> nth=" + i).Locator(".preview-story-area").WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 });
        }
        // The preview frames would start a scan about 100 ms after they render a story.
        await page.WaitForTimeoutAsync(2000);

        // Then
        axeRequests.Count.Is(0, string.Join('\n', axeRequests));
        (await page.FrameLocator(".preview-frame iframe >> nth=0").Locator("body").GetAttributeAsync("data-bs-parent-frame")).Is("docs");
    }

    [Test]
    public async Task PreviewOpenedInNewTab_DoesNotLoadAxe_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var axeRequests = new List<string>();
        page.Request += (_, request) => { if (request.Url.Contains("/axe.")) axeRequests.Add(request.Url); };

        // When
        await page.GotoAsync($"{this._ListenUrl}/iframe.html?viewMode=story&id=components-button--default");
        await page.Locator(".preview-story-area").WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 });
        await page.WaitForTimeoutAsync(2000);

        // Then
        (await page.Locator("body").GetAttributeAsync("data-bs-parent-frame")).Is("unknown");
        axeRequests.Count.Is(0, string.Join('\n', axeRequests));
    }
}
