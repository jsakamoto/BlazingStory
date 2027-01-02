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

    // When too many builds compete for the CPU, the tests that wait for the output of "dotnet run" time out.
    private static readonly SemaphoreSlim _BuildSlots = new(Math.Max(2, Environment.ProcessorCount / 3));

    private Action? _EndBuild;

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
    /// Creates a working directory that contains the fixture test project files, and makes the specified project target the specified framework and use the specified SDK. It waits for its turn to build, which ends with <see cref="EndBuild"/> or <see cref="Dispose"/>.
    /// </summary>
    public static async ValueTask<TestFixtureSpace> CreateAsync(int targetFramework, int sdkVersion, bool allowPrerelease, string projectName)
    {
        var testFixtureSpace = new TestFixtureSpace(projectName);
        try { await testFixtureSpace.PrepareAsync(targetFramework, sdkVersion, allowPrerelease); }
        catch { testFixtureSpace.Dispose(); throw; }
        return testFixtureSpace;
    }

    private async ValueTask PrepareAsync(int targetFramework, int sdkVersion, bool allowPrerelease)
    {
        // Rewrite the test app's .csproj to set TargetFramework and to refer to the BlazingStory project and MSBuild targets by absolute paths.
        CsprojTools.Rewrite(this.TestAppProjDir, $"net{targetFramework}.0", this.BlazingStoryProjDir);

        var projectText = File.ReadAllText(Directory.EnumerateFiles(this.TestAppProjDir, "*.csproj").Single());
        if (projectText.Contains("BlazingStory.csproj"))
        {
            this._EndBuild = (await this.LockLibrarySourcesAsync()).Dispose;
        }
        else
        {
            await _BuildSlots.WaitAsync();
            this._EndBuild = () => _BuildSlots.Release();
        }

        // Create global.json to set SDK version, and verify the used SDK version number.
        this.CreateGlobalJson($"{sdkVersion}.0.0", "latestMinor", allowPrerelease);
        var dotnetVersion = await XProcess.Start("dotnet", "--version", this.TestAppProjDir, ConfigureXProcessOptions).WaitForExitAsync();
        var foundOutput = await dotnetVersion.WaitForOutputAsync(output => output.StartsWith($"{sdkVersion}.0"), millsecondsTimeout: 3000);
        foundOutput.IsTrue(message: $"dotnetVersion.Output is: \"{dotnetVersion.Output}\"");
        dotnetVersion.ExitCode.Is(0, message: dotnetVersion.Output);
    }

    // A build of the libraries writes files, such as CSS and JavaScript, into their source folders, so only one can run at a time.
    // It is a file, because the test projects that use this class can run at the same time.
    private async ValueTask<FileStream> LockLibrarySourcesAsync()
    {
        var objDir = Directory.CreateDirectory(Path.Combine(this.BlazingStoryProjDir, "obj"));
        var lockFilePath = Path.Combine(objDir.FullName, "library-build.lock");
        while (true)
        {
            try { return new FileStream(lockFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { await Task.Delay(500); }
        }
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
        try { await dotnetPublish.WaitForExitAsync(); }
        finally { this.EndBuild(); }
        dotnetPublish.ExitCode.Is(0, message: dotnetPublish.Output);

        var projectName = Path.GetFileName(this.TestAppProjDir);
        return Path.Combine(artifactsPath, "publish", projectName, "release", "wwwroot");
    }

    /// <summary>
    /// Lets the next test build.
    /// </summary>
    public void EndBuild() => Interlocked.Exchange(ref this._EndBuild, null)?.Invoke();

    public void Dispose()
    {
        this.EndBuild();
        this.WorkDir.Dispose();
    }
}
