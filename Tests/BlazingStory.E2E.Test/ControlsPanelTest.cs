using BlazingStory.E2E.Test._Fixtures;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class ControlsPanelTest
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

        // The published app is shared with CodeHighlightingTest, so this class does not publish it again.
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

    // The Controls panel is in the page, and the story is in the preview iframe, so this checks that a value goes through the iframe to the component.
    [TestCase("DateOnlyValue", "date", "2027-01-02", "2027-01-02", "date-only", "2026-06-04")]
    [TestCase("TimeOnlyValue", "time", "01:02:03", "01:02:03", "time-only", "14:35:09")]
    [TestCase("DateTimeValue", "datetime-local", "2027-01-02T03:04:05", "2027-01-02T03:04:05", "date-time", "2026-06-04T14:35:09")]
    [TestCase("DateTimeOffsetValue", "datetime-local", "2027-01-02T03:04:05", "2027-01-02T03:04:05+09:00", "date-time-offset", "2026-06-04T14:35:09+09:00")]
    public async Task DateTimeParameterController_Test(string parameterName, string inputType, string inputValue, string expectedText, string valueClass, string initialText)
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/examples-ui-datetimevalues--default");

        var value = page.FrameLocator("iframe").Locator($".date-time-values .{valueClass}");
        var input = page.Locator($".controls-panel tr:has(td.name span:text-is('{parameterName}')) td.control input[type={inputType}]");
        try { await value.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The story did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        (await value.TextContentAsync()).Is(initialText);

        // When: edit the value on the Controls panel.
        await input.FillAsync(inputValue);

        // Then: the component in the preview iframe gets the value.
        await Assertions.Expect(value).ToHaveTextAsync(expectedText);

        // When: clear the input of the nullable parameter.
        await input.FillAsync("");

        // Then
        await Assertions.Expect(value).ToHaveTextAsync("null");
    }

    [TestCase("story", ".controls-panel")]
    [TestCase("docs", ".docs-page .controls-panel")]
    public async Task HiddenParameter_Test(string viewMode, string panelSelector)
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        // When
        await page.GotoAsync($"{this._ListenUrl}/?path=/{viewMode}/examples-ui-hiddenparameter--{(viewMode == "docs" ? "docs" : "default")}");

        // Then: the hidden parameter has no row, but its argument still goes to the component.
        var rowNames = page.Locator($"{panelSelector} td.name > span:first-child");
        try { await rowNames.First.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The Controls panel did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        (await rowNames.AllTextContentsAsync()).Is("VisibleValue");
        await Assertions.Expect(page.Locator("iframe").First.ContentFrame.Locator(".hidden-parameter .hidden-value")).ToHaveTextAsync("Hidden");
    }
}
