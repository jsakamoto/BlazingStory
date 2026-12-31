using BlazingStory.E2E.Test._Fixtures;
using Microsoft.Playwright;

namespace BlazingStory.E2E.Test;

internal class SettingsTabTest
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

    [Test]
    public async Task AddonTab_OpensFromSettingsMenu_Test()
    {
        // Given
        var page = await this._Browser.NewPageAsync();
        await page.GotoAsync($"{this._ListenUrl}/?path=/settings/about");
        await page.Locator(".settings-about-panel").WaitForAsync(new() { Timeout = 30000 });

        // When
        await page.Locator(".settings-popup-menu .popup-menu-trigger-content").ClickAsync();
        await page.Locator(".settings-popup-menu .command-menu-item", new() { HasText = "Sample Tab" }).ClickAsync();

        // Then
        await Assertions.Expect(page).ToHaveURLAsync($"{this._ListenUrl}/?path=/settings/sample");
        await Assertions.Expect(page.Locator(".tab-button.active")).ToHaveTextAsync("Sample Tab");
        await Assertions.Expect(page.Locator(".sample-settings-tab")).ToHaveTextAsync($"The base URI is {this._ListenUrl}/");
    }
}
