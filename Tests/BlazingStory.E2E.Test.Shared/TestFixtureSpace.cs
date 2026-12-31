using Toolbelt;
using Toolbelt.Diagnostics;

namespace BlazingStory.E2E.Test.Shared;

/// <summary>
/// A class that provides a working directory that contains the fixture test project files.
/// </summary>
public class TestFixtureSpace : IDisposable
{
    // "dotnet test" can leak these to the test process, which pins child builds to the parent's SDK regardless of global.json.
    private static readonly string[] _VariablesToClear = [
        "MSBuildSDKsPath", "MSBuildExtensionsPath", "MSBUILD_EXE_PATH", "DOTNET_HOST_PATH",
        // The C# Dev Kit of VS Code sets these to import its own targets file, which the SDKs older than .NET 10 cannot load.
        "CustomAfterMicrosoftCommonTargets", "CustomAfterMicrosoftCommonCrossTargetingTargets",
        "EnableProjectDataOnBuild", "EnableProjectDataInProjectFolder", "CSDEVKIT_PROJECTDATA_TASKS_ASSEMBLY"];

    /// <summary>
    /// Configures the options of a child process that runs the .NET CLI in a fixture project.
    /// </summary>
    public static void ConfigureXProcessOptions(XProcessOptions options)
    {
        options.WhenDisposing = XProcessTerminate.EntireProcessTree;

        // A null value removes the variable from the child process environment.
        foreach (var name in _VariablesToClear) options.EnvironmentVariables[name] = null!;
    }

    /// <summary>
    /// Creates a working directory that contains the fixture test project files, and makes the specified project target the specified framework and use the specified SDK.
    /// </summary>
    public static async ValueTask<TestFixtureSpace> CreateAsync(int targetFramework, int sdkVersion, bool allowPrerelease, string projectName)
    {
        var testFixtureSpace = new TestFixtureSpace(projectName);

        // Rewrite the test app's .csproj to set TargetFramework and to refer to the BlazingStory project and MSBuild targets by absolute paths.
        var appProjDir = testFixtureSpace.TestAppProjDir;
        CsprojTools.Rewrite(appProjDir, $"net{targetFramework}.0", testFixtureSpace.BlazingStoryProjDir);

        // Create global.json to set SDK version, and verify the used SDK version number.
        testFixtureSpace.CreateGlobalJson($"{sdkVersion}.0.0", "latestMinor", allowPrerelease);
        var dotnetVersion = await XProcess.Start("dotnet", "--version", appProjDir, ConfigureXProcessOptions).WaitForExitAsync();
        var foundOutput = await dotnetVersion.WaitForOutputAsync(output => output.StartsWith($"{sdkVersion}.0"), millsecondsTimeout: 3000);
        foundOutput.IsTrue(message: $"dotnetVersion.Output is: \"{dotnetVersion.Output}\"");
        dotnetVersion.ExitCode.Is(0, message: dotnetVersion.Output);
        return testFixtureSpace;
    }

    /// <summary>
    /// The working directory that contains the fixture test project files.<br/>
    /// The working directory is created by copying the fixture directory into under the output folder of the test project.
    /// </summary>
    public WorkDirectory WorkDir { get; }

    /// <summary>The full path of the BlazingStory project directory.</summary>
    public string BlazingStoryProjDir { get; }

    /// <summary>
    /// Get the full path of the appplication project directory
    /// </summary>
    public string TestAppProjDir { get; }

    /// <summary>
    /// A class that provides a working directory that contains the fixture test project files.
    /// </summary>
    public TestFixtureSpace(string projectName)
    {
        var solutionDir = FileIO.FindContainerDirToAncestor("*.slnx");
        var fixtureDir = Path.Combine(solutionDir, "Tests", "Fixtures");
        // A fixture's own global.json would override the one that CreateGlobalJson writes.
        this.WorkDir = WorkDirectory.CreateCopyFrom(fixtureDir, file => file.Name is not "obj" and not "bin" and not "global.json");
        this.BlazingStoryProjDir = Path.Combine(solutionDir, "BlazingStory");
        this.TestAppProjDir = Path.Combine(this.WorkDir, projectName);
    }

    /// <summary>
    /// Create a global.json file with the specified parameters in the working directory.
    /// </summary>
    public void CreateGlobalJson(string SDKVersion, string versionSuffix, bool allowPrerelease)
    {
        var globalJson = new DotNetSDKVersion(SDKVersion, versionSuffix, allowPrerelease).ToGlobalJsonText();
        File.WriteAllText(Path.Combine(this.WorkDir, "global.json"), globalJson);
    }

    /// <summary>
    /// Publishes the test app as Blazor WebAssembly in the Release configuration, and returns the full path of its published wwwroot folder.
    /// </summary>
    public async ValueTask<string> PublishBlazorWasmAppAsync()
    {
        // The ApplyCompressionNegotiation task of SDK 11.0.100 sometimes fails with a duplicate key while building BlazingStory.csproj, so turn compression off.
        var artifactsPath = Path.Combine(this.WorkDir, "artifacts");
        using var dotnetPublish = XProcess.Start("dotnet", $"publish -c Release -p:CompressionEnabled=false --artifacts-path \"{artifactsPath}\"", this.TestAppProjDir, ConfigureXProcessOptions);
        await dotnetPublish.WaitForExitAsync();
        dotnetPublish.ExitCode.Is(0, message: dotnetPublish.Output);

        var projectName = Path.GetFileName(this.TestAppProjDir);
        return Path.Combine(artifactsPath, "publish", projectName, "release", "wwwroot");
    }

    public void Dispose()
    {
        this.WorkDir.Dispose();
    }
}
