using BlazingStory.E2E.Test._Fixtures;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class KeyboardShortcutsPanelTest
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

        // The published app is shared with CodeHighlightingTest and ControlsPanelTest, so this class does not publish it again.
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
    public async Task TabAndEscape_AreNotRecorded_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        await page.GotoAsync($"{this._ListenUrl}/?path=/settings/shortcuts");

        var inputs = page.Locator(".settings-keyboard-shortcuts-panel .hotkey-editor-input input");
        try { await inputs.First.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The keyboard shortcuts panel did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        var initialValues = await inputs.EvaluateAllAsync<string[]>("inputs => inputs.map(input => input.value)");

        // When: move the focus with Tab and Shift+Tab, and press Escape.
        await inputs.Nth(0).FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(inputs.Nth(1)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(inputs.Nth(0)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(inputs.Nth(0)).ToBeFocusedAsync();

        // Then: none of them is recorded as a shortcut. A focused input is empty, so the second one is left out.
        await inputs.Nth(1).FocusAsync();
        await Assertions.Expect(inputs.Nth(0)).ToHaveValueAsync(initialValues[0]);
        var values = await inputs.EvaluateAllAsync<string[]>("inputs => inputs.map(input => input.value)");
        values.Where((_, i) => i != 1).Is(initialValues.Where((_, i) => i != 1));

        // When: press another key.
        await page.Keyboard.PressAsync("Control+Shift+Y");

        // Then: it is recorded as a shortcut.
        await Assertions.Expect(inputs.Nth(1)).ToHaveValueAsync("⌃ ⇧ Y");
    }
}
