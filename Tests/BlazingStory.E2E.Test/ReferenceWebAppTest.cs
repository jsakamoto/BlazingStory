using BlazingStory.E2E.Test._Fixtures;
using BlazingStory.E2E.Test.Shared;
using Microsoft.Playwright;
using Toolbelt.Diagnostics;

namespace BlazingStory.E2E.Test;

/// <summary>
/// Tests a Blazing Story app on Blazor WebAssembly that references a project of the Web SDK (Issue #171).
/// </summary>
[Parallelizable(ParallelScope.Children)]
internal class ReferenceWebAppTest
{
    [TestCaseSource(typeof(BuildXmlDocCommentTest), nameof(BuildXmlDocCommentTest.TestCases))]
    public async Task BlazorWasm_Build_Test(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Given: the fixture app does not refer to the BlazingStory project, so that the older SDKs can build it.
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease, "EmptyBlazorWasmApp1");
        CsprojTools.Rewrite(Path.Combine(testFixtureSpace.WorkDir, "BlazorWebApp1"), $"net{targetFramework}.0", testFixtureSpace.BlazingStoryProjDir);
        var projPath = Path.Combine(testFixtureSpace.TestAppProjDir, "EmptyBlazorWasmApp1.csproj");
        File.WriteAllText(projPath, File.ReadAllText(projPath).Replace("</Project>",
            """<ItemGroup><ProjectReference Include="..\BlazorWebApp1\BlazorWebApp1.csproj" /></ItemGroup></Project>"""));

        // When
        using var dotnetBuild = XProcess.Start("dotnet", "build", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnetBuild.WaitForExitAsync();

        // Then
        dotnetBuild.ExitCode.Is(0, message: dotnetBuild.Output);
    }

    [Test]
    public async Task BlazorWasm_Publish_Test()
    {
        // Given
        var app = await SharedPublishedApp.GetAsync("BlazingStoryApp4", targetFramework: 11, sdkVersion: 11);
        Microsoft.Playwright.Program.Main(["install", "chromium"]).Is(0);
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync();
        var page = await browser.NewPageAsync();
        var browserLogs = new List<string>();
        page.Console += (_, message) => browserLogs.Add($"[{message.Type}] {message.Text}");

        // When
        await page.GotoAsync($"{app.ListenUrl}/?path=/story/components-greeting--default");

        // Then: the component of the web app is rendered with its scoped CSS.
        var greeting = page.FrameLocator("iframe").Locator("p.greeting");
        try { await greeting.WaitForAsync(new() { Timeout = 30000 }); }
        catch (TimeoutException) { Assert.Fail("The story did not show up. The browser output is:\n" + string.Join('\n', browserLogs)); }
        (await greeting.TextContentAsync()).Is("Hello from the web app");
        (await greeting.EvaluateAsync<string>("e => getComputedStyle(e).color")).Is("rgb(0, 128, 0)");
    }
}
