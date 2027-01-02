using BlazingStory.E2E.Test._Fixtures;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class RenderFragmentArgumentTest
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

        var app = await SharedPublishedApp.GetAsync("BlazingStoryApp1", targetFramework: 11, sdkVersion: 11);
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

    [TestCase("story", "with-link")]
    [TestCase("docs", "docs")]
    public async Task ComponentThatInjectsService_Test(string viewMode, string name)
    {
        // Given: NavLink in the RenderFragment argument injects NavigationManager. (issue #177)
        const string markup = "<a href=\"guide\">Read the guide</a>";
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/{viewMode}/examples-ui-renderfragmentvalue--{name}");

        // Then: the preview shows the link.
        var link = page.Locator("iframe").First.ContentFrame.Locator(".render-fragment-value a");
        try { await link.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The link did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        await Assertions.Expect(link).ToHaveTextAsync("Read the guide");
        await Assertions.Expect(link).ToHaveAttributeAsync("href", "guide");

        // Then: the Controls panel shows its markup.
        await Assertions.Expect(page.Locator(".controls-panel td.control textarea")).ToHaveValueAsync(markup);

        // Then: "Show code" also shows its markup.
        if (viewMode == "docs")
        {
            await page.Locator(".docs-page .first-story .show-code-button").ClickAsync();
            await Assertions.Expect(page.Locator(".docs-page .first-story .code-view code.language-razor")).ToContainTextAsync(markup);
        }

        await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
    }

    // The preview uses the RenderFragment of the story until the user edits it, so its event handlers work. (issue #179)
    [Test]
    public async Task EventHandlerInRenderFragment_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/examples-ui-renderfragmentvalue--with-button");
        var button = page.FrameLocator("iframe").Locator(".render-fragment-value button");
        await Assertions.Expect(button).ToHaveTextAsync("Clicked 0", new() { Timeout = 30000 });

        // When
        await button.ClickAsync();

        // Then
        await Assertions.Expect(button).ToHaveTextAsync("Clicked 1");
    }
}
