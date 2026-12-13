using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using BlazingStory.E2E.Test.Shared;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Builder;
using Toolbelt;
using Toolbelt.Diagnostics;

namespace BlazingStory.VRTTemplate.Test;

/// <summary>
/// Tests a project made from the "blazingstoryvrt" template, in the Playwright container that its devcontainer.json names.
/// </summary>
[Parallelizable(ParallelScope.All)]
public class VRTProjectTest
{
    // Publishing takes minutes, so the tests publish the fixture app once and each serves its own copy.
    private readonly Lazy<Task<(TestFixtureSpace Space, string WebRootPath)>> _PublishedApp = new(PublishFixtureAppAsync);

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        if (this._PublishedApp.IsValueCreated && this._PublishedApp.Value.IsCompletedSuccessfully)
            this._PublishedApp.Value.Result.Space.Dispose();
    }

    [Test, CancelAfter(20 * 60 * 1000)]
    public async Task VRT_Detects_Visual_Change_Test(CancellationToken cancellationToken)
    {
        // Given: the BlazingStoryApp3 fixture, published as Blazor WebAssembly and served on the host.
        var (_, publishedWebRootPath) = await this._PublishedApp.Value;
        using var webRootDir = WorkDirectory.CreateCopyFrom(publishedWebRootPath, _ => true);
        var port = TcpNetwork.GetAvailableTCPv4Port();
        await using var server = await StartServerAsync(webRootDir, port);

        // Given: a VRT project made from the template without any snapshot storage, in the container.
        using var workDir = new WorkDirectory();
        var vrtProjectDir = await CreateVRTProjectAsync(workDir, $"http://localhost:{port}", "--storage none");
        await using var container = await StartContainerAsync(vrtProjectDir, cancellationToken);
        await ExecOrFailAsync(container, cancellationToken, "npm", "install");

        // When: take the baseline screenshots.
        await ExecOrFailAsync(container, cancellationToken, "npm", "run", "snapshots:update");

        // Then: there is one baseline screenshot for each story.
        await AssertOneBaselinePerStoryAsync(container, cancellationToken);

        // Then: the VRT passes while nothing changes.
        await ExecOrFailAsync(container, cancellationToken, "npm", "test");

        // When: change the color of the buttons in the app.
        File.AppendAllText(Path.Combine(webRootDir, "css", "blazor-ui.css"), "\nbutton { background-color: #f00 !important; }\n");
        var vrtResult = await container.ExecAsync(["npm", "test"], cancellationToken);

        // Then: the VRT fails, and makes a diff image for the button story.
        vrtResult.ExitCode.IsNot(0L, message: vrtResult.Stdout + vrtResult.Stderr);
        var diffImages = await ExecOrFailAsync(container, cancellationToken, "find", "test-results", "-name", "*-diff.png");
        diffImages.Contains("components-button--default").IsTrue(message: diffImages);
    }

    [Test, CancelAfter(20 * 60 * 1000)]
    public async Task VRT_Runs_On_App_Under_Subpath_Test(CancellationToken cancellationToken)
    {
        // Given: the BlazingStoryApp3 fixture, served on the host under a subpath, with nothing at the origin root.
        var (_, publishedWebRootPath) = await this._PublishedApp.Value;
        using var siteRootDir = new WorkDirectory();
        var webRootPath = Path.Combine(siteRootDir, "storybook");
        CopyDirectory(publishedWebRootPath, webRootPath);
        RewriteBaseHref(Path.Combine(webRootPath, "index.html"), "/storybook/");
        RewriteBaseHref(Path.Combine(webRootPath, "iframe.html"), "/storybook/");
        var port = TcpNetwork.GetAvailableTCPv4Port();
        await using var server = await StartServerAsync(siteRootDir, port);

        // Given: a VRT project whose base URL is the subpath without a trailing slash, in the container.
        using var workDir = new WorkDirectory();
        var vrtProjectDir = await CreateVRTProjectAsync(workDir, $"http://localhost:{port}/storybook", "--storage none");
        await using var container = await StartContainerAsync(vrtProjectDir, cancellationToken);
        await ExecOrFailAsync(container, cancellationToken, "npm", "install");

        // When: take the baseline screenshots.
        await ExecOrFailAsync(container, cancellationToken, "npm", "run", "snapshots:update");

        // Then: there is one baseline screenshot for each story, and the VRT passes while nothing changes.
        await AssertOneBaselinePerStoryAsync(container, cancellationToken);
        await ExecOrFailAsync(container, cancellationToken, "npm", "test");
    }

    [CancelAfter(10 * 60 * 1000)]
    [TestCase("--storage none")]
    [TestCase("--storage aws --aws-region us-east-1 --aws-bucket vrt-baselines")]
    [TestCase("--storage azure --az-account vrtbaselines --az-container vrt-baselines")]
    [TestCase("--storage gcp --gcp-bucket vrt-baselines")]
    [TestCase("--storage custom")]
    public async Task TypeCheck_Test(string storageOptions, CancellationToken cancellationToken)
    {
        // Given: a VRT project made from the template with the storage, in the container.
        using var workDir = new WorkDirectory();
        var vrtProjectDir = await CreateVRTProjectAsync(workDir, "http://localhost:5000", storageOptions);
        await using var container = await StartContainerAsync(vrtProjectDir, cancellationToken);
        await ExecOrFailAsync(container, cancellationToken, "npm", "install");

        // When/Then: the TypeScript files of the project have no type errors.
        await ExecOrFailAsync(container, cancellationToken, "npx", "tsc", "--noEmit");
    }

    private static async Task<(TestFixtureSpace Space, string WebRootPath)> PublishFixtureAppAsync()
    {
        var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework: 11, sdkVersion: 11, allowPrerelease: false, "BlazingStoryApp3");
        return (testFixtureSpace, await testFixtureSpace.PublishBlazorWasmAppAsync());
    }

    /// <summary>
    /// Starts a web server on the host that serves the specified folder at the specified port, where the container can reach it.
    /// </summary>
    private static async ValueTask<WebApplication> StartServerAsync(string siteRootPath, int port)
    {
        // Docker on Linux reaches the host through the bridge network, not through the loopback.
        var listenHost = OperatingSystem.IsLinux() ? "0.0.0.0" : "localhost";
        return await StaticFileServer.StartAsync(siteRootPath, $"http://{listenHost}:{port}");
    }

    private static void CopyDirectory(string srcDir, string destDir)
    {
        foreach (var srcPath in Directory.EnumerateFiles(srcDir, "*", SearchOption.AllDirectories))
        {
            var destPath = Path.Combine(destDir, Path.GetRelativePath(srcDir, srcPath));
            Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
            File.Copy(srcPath, destPath);
        }
    }

    /// <summary>
    /// Rewrites the base URL of the specified page of the published fixture app, which points at the origin root.
    /// </summary>
    private static void RewriteBaseHref(string htmlPath, string baseHref)
    {
        const string originRootBaseHref = "<base href=\"/\" />";
        var html = File.ReadAllText(htmlPath);
        html.Contains(originRootBaseHref).IsTrue(message: htmlPath);
        File.WriteAllText(htmlPath, html.Replace(originRootBaseHref, $"<base href=\"{baseHref}\" />"));
    }

    private static async Task AssertOneBaselinePerStoryAsync(IContainer container, CancellationToken cancellationToken)
    {
        var stories = JsonNode.Parse(await ExecOrFailAsync(container, cancellationToken, "cat", "tests/stories.json"))!.AsArray();
        (stories.Count > 0).IsTrue();
        // The tests of a VRT project can use the tags of each story.
        var defaultButtonStory = stories.Single(story => story!["id"]!.GetValue<string>() == "components-button--default");
        defaultButtonStory!["tags"]!.AsArray().Select(tag => tag!.GetValue<string>()).Is("beta");
        var baselines = await ExecOrFailAsync(container, cancellationToken, "ls", "tests/vrt.spec.ts-snapshots");
        baselines.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.Is(stories.Count, message: baselines);
    }

    private static async Task<string> CreateVRTProjectAsync(string workDir, string baseUrl, string storageOptions)
    {
        var templateDir = Path.Combine(FileIO.FindContainerDirToAncestor("*.slnx"), "ProjectTemplate", "Content", "BlazingStoryVRT");
        // A custom hive keeps the template out of the "dotnet new" list of this machine.
        var hiveDir = Path.Combine(workDir, "hive");
        var projectDir = Path.Combine(workDir, "VRT");
        await RunDotNetAsync(workDir, $"new install \"{templateDir}\" --debug:custom-hive \"{hiveDir}\"");
        await RunDotNetAsync(workDir, $"new blazingstoryvrt -o \"{projectDir}\" --base-url {baseUrl} {storageOptions} --debug:custom-hive \"{hiveDir}\"");
        return projectDir;
    }

    /// <summary>
    /// Starts a container of the Playwright image that devcontainer.json of the project names, with the project copied into "/work".
    /// </summary>
    private static async Task<IContainer> StartContainerAsync(string vrtProjectDir, CancellationToken cancellationToken)
    {
        var devcontainerJson = File.ReadAllText(Path.Combine(vrtProjectDir, ".devcontainer", "devcontainer.json"));
        var image = Regex.Match(devcontainerJson, @"""image""\s*:\s*""([^""]+)""").Groups[1].Value;
        var container = new ContainerBuilder(image)
            .WithResourceMapping(DirectoryPath.Of(vrtProjectDir), DirectoryPath.Of("/work"))
            .WithWorkingDirectory("/work")
            .WithEntrypoint("tail", "-f", "/dev/null")
            .WithExtraHost("host.docker.internal", "host-gateway")
            .Build();
        await container.StartAsync(cancellationToken);
        return container;
    }

    private static async Task RunDotNetAsync(string workDir, string arguments)
    {
        using var dotnet = XProcess.Start("dotnet", arguments, workDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnet.WaitForExitAsync();
        dotnet.ExitCode.Is(0, message: dotnet.Output);
    }

    private static async Task<string> ExecOrFailAsync(IContainer container, CancellationToken cancellationToken, params string[] command)
    {
        var result = await container.ExecAsync(command, cancellationToken);
        result.ExitCode.Is(0L, message: $"\"{string.Join(' ', command)}\" failed in the container (exit code {result.ExitCode}).\n{result.Stdout}\n{result.Stderr}");
        return result.Stdout;
    }
}
