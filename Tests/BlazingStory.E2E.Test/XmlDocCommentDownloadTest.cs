using BlazingStory.E2E.Test.Shared;
using Microsoft.Playwright;
using Toolbelt.Diagnostics;

namespace BlazingStory.E2E.Test;

internal class XmlDocCommentDownloadTest
{
    [Test]
    public async Task BlazorWasm_DotNetRun_DownloadsOnlyNeededXmlDocComments_Test()
    {
        // Given
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        exitCode.Is(0);

        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework: 11, sdkVersion: 11, allowPrerelease: false, "BlazingStoryApp1");
        var listenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        using var dotnetRun = XProcess.Start("dotnet", $"run --urls {listenUrl}", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        var success = await dotnetRun.WaitForOutputAsync(output => output.TrimStart().StartsWith("Now listening on: http"), options => options.IdleTimeout = 30000);
        success.IsTrue(message: dotnetRun.Output);

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");
        var xmlFileNames = new List<string>();
        page.Request += (_, request) => { if (request.Url.EndsWith(".xml")) lock (xmlFileNames) xmlFileNames.Add(request.Url.Split('/').Last()); };

        // When: open a story, and the Controls panel reads the XML documentation file of the component.
        await page.GotoAsync($"{listenUrl}/?path=/story/examples-ui-button--default");

        // Then: the summary of the parameter is shown, and the runtime did not download the other XML files while it booted (Issue #172).
        var textParameterName = page.Locator(".controls-panel td.name:has(span:text-is('Text'))");
        try { await Assertions.Expect(textParameterName).ToHaveAttributeAsync("title", "Set a text that is button caption.", new() { Timeout = 30000 }); }
        catch (PlaywrightException) { Assert.Fail("The summary of the parameter was not shown. The browser output is:\n" + string.Join('\n', browserLogs)); }
        lock (xmlFileNames) string.Join(", ", xmlFileNames.Distinct().Order()).Is("RazorClassLib1.xml");

        dotnetRun.Process.Kill(entireProcessTree: true);
    }
}
