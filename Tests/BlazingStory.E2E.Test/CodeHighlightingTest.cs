using BlazingStory.E2E.Test._Fixtures;
using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class CodeHighlightingTest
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

        this._TestFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework: 11, sdkVersion: 11, allowPrerelease: false, "BlazingStoryApp1");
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

    // "html" and "csharp" come from the language registry of Blazing Story, and "json" and "typescript" from the one of the app.
    [TestCase("html", "tag")]
    [TestCase("csharp", "keyword")]
    [TestCase("json", "property")]
    [TestCase("typescript", "keyword")]
    public async Task MarkdownPage_CodeBlock_Test(string language, string tokenType)
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/custom/examples-sample-of-markdown");

        // Then
        var codeBlock = page.Locator($".custom-page-contents pre:has(code.language-{language})");
        try { await codeBlock.Locator($"code .token.{tokenType}").First.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail($"The {language} code block was not highlighted. The browser output is:\n" + string.Join('\n', browserLogs)); }
        (await codeBlock.Locator(".corner-button").TextContentAsync())!.Trim().Is("Copy");
    }

    [Test]
    public async Task DocsPage_ShowCode_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        await page.GotoAsync($"{this._ListenUrl}/?path=/docs/examples-ui-button--docs");

        // When
        var showCodeButton = page.Locator(".docs-page .first-story .show-code-button");
        try { await showCodeButton.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The Docs page did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        await showCodeButton.ClickAsync();

        // Then
        var tag = page.Locator(".docs-page .first-story .code-view code.language-razor .token.tag").First;
        try { await tag.WaitForAsync(new() { State = WaitForSelectorState.Attached, Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The code of the story was not highlighted. The browser output is:\n" + string.Join('\n', browserLogs)); }
        (await tag.TextContentAsync()).Is(text => text!.Contains("Button"));
    }
}
