using System.Text.RegularExpressions;
using BlazingStory.E2E.Test._Fixtures;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class BrowserHistoryTest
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

        // The published app is shared with other test classes, so this class does not publish it again.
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

    [Test]
    public async Task BackAndForward_KeepManagerAndPreviewFrameOnTheSameStory_Test()
    {
        // Given: three stories are opened one after another.
        var page = await this.OpenStoryAsync("default", "default");
        await ClickStoryAsync(page, "primary", "primary");
        await ClickStoryAsync(page, "danger", "danger!");

        // When, Then: each move in the browser history changes both of the manager window and the preview frame.
        await page.EvaluateAsync("() => { history.back(); }");
        await AssertStoryAsync(page, "primary", "primary");

        await page.EvaluateAsync("() => { history.back(); }");
        await AssertStoryAsync(page, "default", "default");

        await page.EvaluateAsync("() => { history.go(2); }");
        await AssertStoryAsync(page, "danger", "danger!");

        await page.EvaluateAsync("() => { history.go(-2); }");
        await AssertStoryAsync(page, "default", "default");
    }

    [Test]
    public async Task Back_AfterEditingArgument_ReturnsToThePreviousStory_Test()
    {
        // Given: an argument is edited on the Controls panel.
        var page = await this.OpenStoryAsync("default", "default");
        await ClickStoryAsync(page, "danger", "danger!");
        await page.Locator(".controls-panel tr:has(td.name span:text-is('Text')) td.control textarea").FillAsync("Edited");
        await AssertStoryAsync(page, "danger", "edited");

        // When
        await page.EvaluateAsync("() => { history.back(); }");

        // Then
        await AssertStoryAsync(page, "default", "default");
    }

    [Test]
    public async Task Back_FromDocsPage_ReturnsToTheStory_Test()
    {
        // Given: the Docs page takes over the preview frame of the canvas page.
        var page = await this.OpenStoryAsync("primary", "primary");
        await page.Locator("a[href$='/docs/examples-ui-button--docs']").First.ClickAsync();
        await Assertions.Expect(page.Locator(".pooled-iframe iframe").First.ContentFrame.Locator(".preview-story-area button")).ToHaveTextAsync("default");

        // When
        await page.EvaluateAsync("() => { history.back(); }");

        // Then
        await AssertStoryAsync(page, "primary", "primary");
    }

    [Test]
    public async Task UnknownStory_ShowsMessageAndKeepsAppWorking_Test()
    {
        // Given: the URL has the ID of a story that does not exist.
        var page = await this._Browser.NewPageAsync();
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/unknown--story");
        var message = page.FrameLocator(".pooled-iframe iframe").Locator(".nothing-to-address");
        await Assertions.Expect(message).ToContainTextAsync("unknown--story", new() { Timeout = 30000 });

        // When, Then: an existing story opens, and the browser history goes back to the message, not to the story.
        await page.Locator("button.action[title='UI']").ClickAsync();
        await page.Locator("button.action[title='Button']").ClickAsync(); // This also opens the Docs page.
        await ClickStoryAsync(page, "primary", "primary");
        await page.EvaluateAsync("() => { history.go(-2); }");
        await Assertions.Expect(message).ToContainTextAsync("unknown--story");

        // When, Then: the settings page closes to the last story that was open.
        await ClickStoryAsync(page, "danger", "danger!");
        await page.Locator(".settings-popup-menu .popup-menu-trigger-content").ClickAsync();
        await page.Locator(".settings-popup-menu .command-menu-item", new() { HasText = "Sample Tab" }).ClickAsync();
        await page.Locator(".sample-settings-tab").WaitForAsync();
        await page.GetByTitle("Close settings page").ClickAsync();
        await AssertStoryAsync(page, "danger", "danger!");
    }

    private async Task<IPage> OpenStoryAsync(string storyName, string buttonText)
    {
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/examples-ui-button--{storyName}");

        try { await page.FrameLocator(".pooled-iframe iframe").Locator(".preview-story-area button").WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The story did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        await AssertStoryAsync(page, storyName, buttonText);
        return page;
    }

    private static async Task ClickStoryAsync(IPage page, string storyName, string buttonText)
    {
        await page.Locator($"a[href$='/story/examples-ui-button--{storyName}']").First.ClickAsync();
        await AssertStoryAsync(page, storyName, buttonText);
    }

    private static async Task AssertStoryAsync(IPage page, string storyName, string buttonText)
    {
        await Assertions.Expect(page).ToHaveURLAsync(new Regex($"/story/examples-ui-button--{storyName}$"));
        await Assertions.Expect(page.FrameLocator(".pooled-iframe iframe").Locator(".preview-story-area button")).ToHaveTextAsync(buttonText);
    }
}
