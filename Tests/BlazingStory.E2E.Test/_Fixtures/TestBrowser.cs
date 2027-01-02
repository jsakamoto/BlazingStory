using Microsoft.Playwright;

namespace BlazingStory.E2E.Test._Fixtures;

/// <summary>
/// Launches the browser of Playwright.
/// </summary>
internal static class TestBrowser
{
    // The test classes run at the same time, so they share one installation. It downloads the browser only when it is not installed yet.
    private static readonly Lazy<int> _InstallExitCode = new(() => Microsoft.Playwright.Program.Main(["install", "chromium"]));

    internal static async Task<IBrowser> LaunchAsync(IPlaywright playwright)
    {
        _InstallExitCode.Value.Is(0);
        return await playwright.Chromium.LaunchAsync();
    }
}
