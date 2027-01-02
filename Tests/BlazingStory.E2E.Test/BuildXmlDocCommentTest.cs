using System.IO.Compression;
using System.Xml.Linq;
using System.Xml.XPath;
using BlazingStory.E2E.Test.Shared;
using Toolbelt.Diagnostics;

namespace BlazingStory.E2E.Test;

[Parallelizable(ParallelScope.Children)]
internal class BuildXmlDocCommentTest
{
    // targetFramework, sdkVersion, allowPrerelease
    public static IEnumerable<object[]> TestCases { get; } = [
        [ 8,  8, false],
        [ 8,  9, false],
        [ 9,  9, false],
        [ 8, 10, false],
        [ 9, 10, false],
        [10, 10, false],
        [ 8, 11, false],
        [ 9, 11, false],
        [10, 11, false],
        [11, 11, false],
    ];

    [TestCaseSource(nameof(TestCases))]
    public async Task BlazorWasm_DotNetRun_Test(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Given
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease, "EmptyBlazorWasmApp1");

        // When
        var listenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        using var dotnetRun = XProcess.Start("dotnet", $"run --urls {listenUrl}", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        var success = await dotnetRun.WaitForOutputAsync(output => output.TrimStart().StartsWith("Now listening on: http"), options => options.IdleTimeout = 30000);
        success.IsTrue(message: dotnetRun.Output);

        // Then
        var xdocCommentForApp = XDocument.Load(uri: $"{listenUrl}/_framework/EmptyBlazorWasmApp1.xml");
        xdocCommentForApp.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("EmptyBlazorWasmApp1");

        var xdocCommentForLib = XDocument.Load(uri: $"{listenUrl}/_framework/RazorClassLib1.xml");
        xdocCommentForLib.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("RazorClassLib1");

        var xdocCommentForFramework = XDocument.Load(uri: $"{listenUrl}/_framework/Microsoft.AspNetCore.Components.Web.xml");
        xdocCommentForFramework.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("Microsoft.AspNetCore.Components.Web");

        dotnetRun.Process.Kill(entireProcessTree: true);
    }

    [TestCaseSource(nameof(TestCases))]
    public async Task BlazorWasm_IncrementalBuild_DotNetRun_Test(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Given
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease, "EmptyBlazorWasmApp1");
        await BuildAsync(testFixtureSpace.TestAppProjDir);

        // When
        var buttonRazorPath = Path.Combine(testFixtureSpace.WorkDir, "RazorClassLib1", "Components", "Button", "Button.razor");
        File.WriteAllText(buttonRazorPath, File.ReadAllText(buttonRazorPath).Replace("Set a text that is button caption.", "Set a changed caption."));
        await BuildAsync(testFixtureSpace.TestAppProjDir);

        var listenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        using var dotnetRun = XProcess.Start("dotnet", $"run --no-build --urls {listenUrl}", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        var success = await dotnetRun.WaitForOutputAsync(output => output.TrimStart().StartsWith("Now listening on: http"), options => options.IdleTimeout = 30000);
        success.IsTrue(message: dotnetRun.Output);

        // Then: the compressed response, which a browser gets, must have the new content (Issue #164).
        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.AcceptEncoding.Add(new("gzip"));
        var stream = await httpClient.GetStreamAsync($"{listenUrl}/_framework/RazorClassLib1.xml");
        if (sdkVersion > 8) stream = new GZipStream(stream, CompressionMode.Decompress); // It throws when the response is not compressed. The SDK 8 does not compress it.
        using var reader = new StreamReader(stream);
        var xdocCommentForLib = await reader.ReadToEndAsync();
        xdocCommentForLib.Contains("Set a changed caption.").IsTrue(message: xdocCommentForLib);

        dotnetRun.Process.Kill(entireProcessTree: true);
    }

    private static async ValueTask BuildAsync(string projectDir)
    {
        using var dotnetBuild = XProcess.Start("dotnet", "build", projectDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnetBuild.WaitForExitAsync();
        dotnetBuild.ExitCode.Is(0, message: dotnetBuild.Output);
    }

    [TestCaseSource(nameof(TestCases))]
    public async Task BlazorWasm_Publish_Test(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Given
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease, "EmptyBlazorWasmApp1");

        // When
        using var dotnetPublish = XProcess.Start("dotnet", "publish -c Release -p BlazorEnableCompression=false", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnetPublish.WaitForExitAsync();
        dotnetPublish.ExitCode.Is(0, message: dotnetPublish.Output);

        // Then
        var frameworkDir = Path.Combine(testFixtureSpace.TestAppProjDir, "bin", "Release", $"net{targetFramework}.0", "publish", "wwwroot", "_framework");
        var xdocCommentForApp = XDocument.Load(uri: Path.Combine(frameworkDir, "EmptyBlazorWasmApp1.xml"));
        xdocCommentForApp.XPathSelectElement("doc/assembly/name").IsNotNull().Value.Is("EmptyBlazorWasmApp1");

        var xdocCommentForLib = XDocument.Load(uri: Path.Combine(frameworkDir, "RazorClassLib1.xml"));
        xdocCommentForLib.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("RazorClassLib1");

        var xdocCommentForFramework = XDocument.Load(uri: Path.Combine(frameworkDir, "Microsoft.AspNetCore.Components.Web.xml"));
        xdocCommentForFramework.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("Microsoft.AspNetCore.Components.Web");
    }

    [TestCaseSource(nameof(TestCases))]
    public async Task BlazorServer_DotNetRun_Test(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Given
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease, "EmptyBlazorServerApp1");

        // When
        var listenUrl = $"http://localhost:{TcpNetwork.GetAvailableTCPv4Port()}";
        using var dotnetRun = XProcess.Start("dotnet", $"run --urls {listenUrl}", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        var success = await dotnetRun.WaitForOutputAsync(output => output.TrimStart().StartsWith("Now listening on: http"), millsecondsTimeout: 30000);
        success.IsTrue(message: dotnetRun.Output);

        // Then
        var outputDir = Path.Combine(testFixtureSpace.TestAppProjDir, "bin", "Debug", $"net{targetFramework}.0");
        var xdocCommentForApp = XDocument.Load(uri: Path.Combine(outputDir, "EmptyBlazorServerApp1.xml"));
        xdocCommentForApp.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("EmptyBlazorServerApp1");

        var xdocCommentForLib = XDocument.Load(uri: Path.Combine(outputDir, "RazorClassLib1.xml"));
        xdocCommentForLib.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("RazorClassLib1");

        var xdocCommentForFramework = XDocument.Load(uri: Path.Combine(outputDir, "Microsoft.AspNetCore.Components.Web.xml"));
        xdocCommentForFramework.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("Microsoft.AspNetCore.Components.Web");

        dotnetRun.Process.Kill(entireProcessTree: true);
    }

    [TestCaseSource(nameof(TestCases))]
    public async Task BlazorServer_Publish_Test(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Given
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease, "EmptyBlazorServerApp1");

        // When
        using var dotnetPublish = XProcess.Start("dotnet", "publish -c Release", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnetPublish.WaitForExitAsync();
        dotnetPublish.ExitCode.Is(0, message: dotnetPublish.Output);

        // Then
        var publishDir = Path.Combine(testFixtureSpace.TestAppProjDir, "bin", "Release", $"net{targetFramework}.0", "publish");
        var xdocCommentForApp = XDocument.Load(uri: Path.Combine(publishDir, "EmptyBlazorServerApp1.xml"));
        xdocCommentForApp.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("EmptyBlazorServerApp1");

        var xdocCommentForLib = XDocument.Load(uri: Path.Combine(publishDir, "RazorClassLib1.xml"));
        xdocCommentForLib.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("RazorClassLib1");

        var xdocCommentForFramework = XDocument.Load(uri: Path.Combine(publishDir, "Microsoft.AspNetCore.Components.Web.xml"));
        xdocCommentForFramework.XPathSelectElement("/doc/assembly/name").IsNotNull().Value.Is("Microsoft.AspNetCore.Components.Web");
    }
}
