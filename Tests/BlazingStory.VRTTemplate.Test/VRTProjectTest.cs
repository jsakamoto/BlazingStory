using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using BlazingStory.E2E.Test.Shared;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Toolbelt;
using Toolbelt.Diagnostics;

namespace BlazingStory.VRTTemplate.Test;

/// <summary>
/// Tests a project made from the "blazingstoryvrt" template, in the Playwright container that its devcontainer.json names.
/// </summary>
[Parallelizable(ParallelScope.All)]
public class VRTProjectTest
{
    [Test, CancelAfter(20 * 60 * 1000)]
    public async Task VRT_Detects_Visual_Change_Test(CancellationToken cancellationToken)
    {
        // Given: the BlazingStoryApp3 fixture, published as Blazor WebAssembly and served on the host.
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework: 11, sdkVersion: 11, allowPrerelease: false, "BlazingStoryApp3");
        var webRootPath = await testFixtureSpace.PublishBlazorWasmAppAsync();
        var port = TcpNetwork.GetAvailableTCPv4Port();
        // Docker on Linux reaches the host through the bridge network, not through the loopback.
        var listenHost = OperatingSystem.IsLinux() ? "0.0.0.0" : "localhost";
        await using var server = await StaticFileServer.StartAsync(webRootPath, $"http://{listenHost}:{port}");

        // Given: a VRT project made from the template without any snapshot storage, in the container.
        using var workDir = new WorkDirectory();
        var vrtProjectDir = await CreateVRTProjectAsync(workDir, $"http://localhost:{port}", "--storage none");
        await using var container = await StartContainerAsync(vrtProjectDir, cancellationToken);
        await ExecOrFailAsync(container, cancellationToken, "npm", "install");

        // When: take the baseline screenshots.
        await ExecOrFailAsync(container, cancellationToken, "npm", "run", "snapshots:update");

        // Then: there is one baseline screenshot for each story.
        var stories = JsonNode.Parse(await ExecOrFailAsync(container, cancellationToken, "cat", "tests/stories.json"))!.AsArray();
        (stories.Count > 0).IsTrue();
        var baselines = await ExecOrFailAsync(container, cancellationToken, "ls", "tests/vrt.spec.ts-snapshots");
        baselines.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.Is(stories.Count, message: baselines);

        // Then: the VRT passes while nothing changes.
        await ExecOrFailAsync(container, cancellationToken, "npm", "test");

        // When: change the color of the buttons in the app.
        File.AppendAllText(Path.Combine(webRootPath, "css", "blazor-ui.css"), "\nbutton { background-color: #f00 !important; }\n");
        var vrtResult = await container.ExecAsync(["npm", "test"], cancellationToken);

        // Then: the VRT fails, and makes a diff image for the button story.
        vrtResult.ExitCode.IsNot(0L, message: vrtResult.Stdout + vrtResult.Stderr);
        var diffImages = await ExecOrFailAsync(container, cancellationToken, "find", "test-results", "-name", "*-diff.png");
        diffImages.Contains("components-button--default").IsTrue(message: diffImages);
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
