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

    [Test]
    public async Task SearchableSelect_KeyboardNavigation_Test()
    {
        // Given: an enum parameter with more than 20 values shows the searchable select.
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/examples-largeenumselect--default");

        var value = page.FrameLocator("iframe").Locator(".container div").First;
        var input = page.Locator(".controls-panel tr:has(td.name span:text-is('Value1')) td.control input.searchable-select-input");
        var activeOption = page.Locator(".controls-panel .searchable-select-option.active");
        try { await input.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The Controls panel did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        await Assertions.Expect(value).ToHaveTextAsync("Value1: Alpha");

        // When: filter the options. "e" matches Beta, Delta, Epsilon, Zeta, Eta, and more.
        await input.FocusAsync();
        await input.PressSequentiallyAsync("e");

        // Then: the first match is active.
        await Assertions.Expect(activeOption).ToHaveTextAsync("Beta");

        // When: move the active option, and select it with the Enter key.
        await input.PressAsync("ArrowDown");
        await input.PressAsync("ArrowDown");
        await input.PressAsync("ArrowUp");
        await Assertions.Expect(activeOption).ToHaveTextAsync("Delta");
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-activedescendant", await activeOption.GetAttributeAsync("id") ?? "");
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-controls", await page.Locator(".controls-panel [role=listbox]").GetAttributeAsync("id") ?? "");
        await input.PressAsync("Enter");

        // Then: the component in the preview iframe gets the value, and the drop-down list is closed.
        await Assertions.Expect(value).ToHaveTextAsync("Value1: Delta");
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
        // The closed list is not in the DOM, so aria-controls must not refer to it.
        (await input.GetAttributeAsync("aria-controls")).IsNull();

        // When: open the drop-down list again with the arrow key, and go down to the last option.
        await input.PressAsync("ArrowDown");
        await Assertions.Expect(activeOption).ToHaveTextAsync("Delta");
        for (var i = 0; i < 40; i++) await input.PressAsync("ArrowDown");

        // Then: the active option stops at the last one, and it is scrolled into view.
        await Assertions.Expect(activeOption).ToHaveTextAsync("Violet");
        await Assertions.Expect(activeOption).ToBeInViewportAsync();

        // When: rest the mouse pointer on the list, and go up. The list scrolls under the pointer.
        await activeOption.HoverAsync();
        for (var i = 0; i < 10; i++)
        {
            await input.PressAsync("ArrowUp");
            // Give the browser time to update the hover state after each scroll.
            await page.WaitForTimeoutAsync(100);
        }

        // Then: the option under the pointer does not take the active state from the arrow keys.
        await Assertions.Expect(activeOption).ToHaveTextAsync("Phi");
        await Assertions.Expect(activeOption).ToBeInViewportAsync();

        // When: close the drop-down list with the Escape key.
        await input.PressAsync("Escape");

        // Then: the value does not change.
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(value).ToHaveTextAsync("Value1: Delta");

        foreach (var (openKey, closeKey) in new[] { ("F4", "F4"), ("Alt+ArrowDown", "Alt+ArrowUp") })
        {
            // When: open the drop-down list with the key.
            await input.PressAsync(openKey);

            // Then: the selected option is active.
            await Assertions.Expect(input).ToHaveAttributeAsync("aria-expanded", "true");
            await Assertions.Expect(activeOption).ToHaveTextAsync("Delta");

            // When: move the active option, and close the list with the key.
            await input.PressAsync("ArrowDown");
            await Assertions.Expect(activeOption).ToHaveTextAsync("Epsilon");
            await input.PressAsync(closeKey);

            // Then: the value does not change.
            await Assertions.Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
            await Assertions.Expect(value).ToHaveTextAsync("Value1: Delta");
        }

        // When: press Alt+Down twice.
        await input.PressAsync("Alt+ArrowDown");
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-expanded", "true");
        await input.PressAsync("Alt+ArrowDown");

        // Then: the list stays open, and the selected option stays active.
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(activeOption).ToHaveTextAsync("Delta");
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

    [TestCase("no-args", "", "Edited")]
    [TestCase("with-other-arg", "Other", "Edited")]
    public async Task DefaultValue_Test(string storyName, string initialOtherText, string editedOtherText)
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        ILocator Editor(string parameterName, string inputSelector) => page.Locator($".controls-panel tr:has(td.name span:text-is('{parameterName}')) td.control {inputSelector}");

        async Task AssertValuesAsync(ILocator story, string otherText)
        {
            await Assertions.Expect(story.Locator(".text")).ToHaveTextAsync("Default");
            await Assertions.Expect(story.Locator(".number")).ToHaveTextAsync("5");
            await Assertions.Expect(story.Locator(".other-text")).ToHaveTextAsync(otherText);
        }

        async Task AssertEditorsAsync(string otherText)
        {
            await Assertions.Expect(Editor("Text", "textarea")).ToHaveValueAsync("Default");
            await Assertions.Expect(Editor("Number", "input[type=number]")).ToHaveValueAsync("5");
            await Assertions.Expect(Editor("OtherText", "textarea")).ToHaveValueAsync(otherText);
        }

        // When: open the story.
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/examples-ui-defaultvalues--{storyName}");

        // Then: the Controls panel and the preview have the same values from the start.
        var story = page.FrameLocator("iframe").Locator(".default-values");
        try { await story.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The story did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        await AssertValuesAsync(story, initialOtherText);
        await AssertEditorsAsync(initialOtherText);

        // When: edit another parameter.
        await Editor("OtherText", "textarea").FillAsync(editedOtherText);

        // Then
        await AssertValuesAsync(story, editedOtherText);
        await AssertEditorsAsync(editedOtherText);

        // When: reset the arguments.
        await page.Locator(".controls-panel .reset-button").ClickAsync();

        // Then: the preview does not keep the edited value, also when the story has no initial value for it. (issue #180)
        await AssertValuesAsync(story, initialOtherText);
        await AssertEditorsAsync(initialOtherText);

        // When: open the preview frame by itself, without any arguments in the URL.
        await page.GotoAsync($"{this._ListenUrl}/iframe.html?viewMode=story&id=examples-ui-defaultvalues--{storyName}");

        // Then
        await AssertValuesAsync(page.Locator(".default-values"), initialOtherText);
    }

    [Test]
    public async Task ListValues_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        ILocator Editor(string parameterName) => page.Locator($".controls-panel tr:has(td.name span:text-is('{parameterName}')) td.control");
        var story = page.FrameLocator("iframe").Locator(".list-values");

        async Task AssertValuesAsync(string numbers, string texts)
        {
            await Assertions.Expect(story.Locator(".numbers")).ToHaveTextAsync(numbers);
            await Assertions.Expect(story.Locator(".texts")).ToHaveTextAsync(texts);
            // The items of a custom class cannot go through the URL, so the preview always keeps the list of the story. (issue #179)
            await Assertions.Expect(story.Locator(".people")).ToHaveTextAsync("Alice,Bob");
        }

        // When: open the story.
        await page.GotoAsync($"{this._ListenUrl}/?path=/story/examples-ui-listvalues--default");

        // Then
        try { await story.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The story did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        await AssertValuesAsync("1,2", "[a,b]");

        // When: edit the list of numbers.
        await Editor("Numbers").Locator("input[type=number]").First.FillAsync("5");

        // Then
        await AssertValuesAsync("5,2", "[a,b]");

        // When: remove the only item of the list of strings.
        await Editor("Texts").Locator(".array-item button").ClickAsync();

        // Then
        await AssertValuesAsync("5,2", "");

        // When: add an item, which is an empty string.
        await Editor("Texts").GetByText("Add Item", new() { Exact = true }).ClickAsync();

        // Then
        await AssertValuesAsync("5,2", "[]");

        // When: replace all the items of the list of objects with one new item, which is null.
        await Editor("People").Locator(".array-item button").First.ClickAsync();
        await Editor("People").Locator(".array-item button").First.ClickAsync();
        await Editor("People").GetByText("Add Item", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(Editor("People").Locator(".array-item")).ToHaveCountAsync(1);
        await Editor("Numbers").Locator("input[type=number]").First.FillAsync("6");

        // Then
        await AssertValuesAsync("6,2", "[]");

        // When: reset the arguments.
        await page.Locator(".controls-panel .reset-button").ClickAsync();

        // Then
        await AssertValuesAsync("1,2", "[a,b]");
        await Assertions.Expect(Editor("People").Locator(".array-item")).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
    }
}
