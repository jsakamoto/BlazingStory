using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BlazingStory.E2E.Test._Fixtures;
using Toolbelt.Diagnostics;

namespace BlazingStory.E2E.Test;

[Parallelizable(ParallelScope.Children)]
internal class StoryTemplatesTest
{
    // targetFramework, sdkVersion
    public static IEnumerable<object[]> TestCases { get; } = [
        [ 8,  8],
        [ 9,  9],
        [10, 10],
        [11, 11],
        [ 8, 11],
    ];

    [TestCaseSource(nameof(TestCases))]
    public async Task Build_Test(int targetFramework, int sdkVersion)
    {
        // Given
        using var testFixtureSpace = await TestFixtureSpace.CreateAsync(targetFramework, sdkVersion, allowPrerelease: false, "StoryTemplatesLib1");

        // When
        // No PDB, because the path of the PDB file that every .NET assembly records is not what this test checks.
        using var dotnetBuild = XProcess.Start("dotnet", "build -p:DebugType=none", testFixtureSpace.TestAppProjDir, TestFixtureSpace.ConfigureXProcessOptions);
        await dotnetBuild.WaitForExitAsync();
        dotnetBuild.ExitCode.Is(0, message: dotnetBuild.Output);

        // Then
        // The assembly does not contain the path of the folder where it was built.
        var assemblyPath = Path.Combine(testFixtureSpace.TestAppProjDir, "bin", "Debug", $"net{targetFramework}.0", "StoryTemplatesLib1.dll");
        var assemblyBytes = File.ReadAllBytes(assemblyPath);
        var workDir = (string)testFixtureSpace.WorkDir;
        foreach (var encoding in new[] { Encoding.UTF8, Encoding.Unicode })
        {
            var assemblyText = encoding.GetString(assemblyBytes);
            assemblyText.Contains(workDir, StringComparison.OrdinalIgnoreCase).IsFalse();
            assemblyText.Contains(workDir.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase).IsFalse();
        }

        // Every stories component has the resource of its templates, named after the type name that the Razor compiler gave it.
        var loadContext = new AssemblyLoadContext(name: null, isCollectible: true);
        try
        {
            var assembly = loadContext.LoadFromStream(new MemoryStream(assemblyBytes));
            var storiesTypes = assembly.GetTypes().Where(t => Regex.IsMatch(t.Name, @"_stor(y|ies)(`\d+)?$")).ToArray();
            storiesTypes.Length.Is(13);
            foreach (var type in storiesTypes)
            {
                using var stream = assembly.GetManifestResourceStream("BlazingStory.StoryTemplates/" + type.FullName);
                stream.IsNotNull(message: $"No templates for {type.FullName}");
                using var templates = JsonDocument.Parse(stream);
                templates.RootElement.GetProperty("Default").GetString().IsNotNull().Is(t => t.StartsWith("<p>") && t.EndsWith("</p>"));
            }

            using var escapingStream = assembly.GetManifestResourceStream("BlazingStory.StoryTemplates/StoryTemplatesLib1.Stories.Escaping_stories").IsNotNull();
            using var escaping = JsonDocument.Parse(escapingStream);
            escaping.RootElement.GetProperty("Comma, Slash / Backslash \\").GetString().Is("<p class=\"path\">C:\\Users</p>\n\t<p>Tab</p>");
        }
        finally { loadContext.Unload(); }
    }
}
