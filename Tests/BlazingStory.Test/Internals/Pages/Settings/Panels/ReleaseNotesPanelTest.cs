using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;
using BlazingStory.Components;
using BlazingStory.Internals.Pages.Settings.Panels;
using BlazingStory.Internals.Services;
using BlazingStory.Test._Fixtures;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Toolbelt;
using Toolbelt.Blazor.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Pages.Settings.Panels;

internal class ReleaseNotesPanelTest
{
    [Test]
    public async Task BuildAndRenderReleaseNotes()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var input = Path.Combine(dir, "notes.txt");
            var outputDirectory = Path.Combine(dir, "_content", "BlazingStory");
            var output = Path.Combine(outputDirectory, "RELEASE-NOTES.0.json");
            var project = Path.Combine(dir, "test.proj");
            var releaseNotes = """
                v.1.0
                - `<Stories>` and <script>unsafe</script> (Issue #78, PR jsakamoto/BlazingStory#152 by @WimVdSElia)
                - PR jsakamoto/BlazingStory#12 in Toolbelt.Blazor.SplitContainer; @bad_login; Issue #12oops
                v.0.9
                - Last entry
                """ + string.Concat(Enumerable.Range(0, 20).Select(index => $"\nv.0.8.{index}\n- Older entry {index}"));
            await File.WriteAllTextAsync(input, releaseNotes);
            new XDocument(new XElement("Project",
                new XElement("Import", new XAttribute("Project", Path.Combine(FileIO.FindContainerDirToAncestor("*.slnx"), "build", "ReleaseNotesAst.targets"))),
                new XElement("Target", new XAttribute("Name", "Run"),
                    new XElement("_BS_GenerateReleaseNotesAst",
                        new XAttribute("InputFile", input), new XAttribute("OutputDirectory", outputDirectory))))).Save(project);

            async Task RunTask()
            {
                using var process = Process.Start(new ProcessStartInfo("dotnet")
                {
                    ArgumentList = { "msbuild", project, "-t:Run", "-v:quiet" },
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                })!;
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                Assert.That(process.ExitCode, Is.Zero, (await stdout) + (await stderr));
            }

            await RunTask();
            var timestamp = File.GetLastWriteTimeUtc(output);
            await RunTask();
            Assert.That(File.GetLastWriteTimeUtc(output), Is.EqualTo(timestamp));

            var json = await File.ReadAllTextAsync(output);
            var page = JsonSerializer.Deserialize<ReleaseNotesPage>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            var sections = page.Versions;
            Assert.That(page.TotalPageCount, Is.EqualTo(2));
            Assert.That(page.CurrentPageIndex, Is.Zero);
            Assert.That(sections.Length, Is.EqualTo(20));
            Assert.That(sections[0].Changes[0].First().Type, Is.EqualTo("code"));
            Assert.That(sections[0].Changes[0].First().Text, Is.EqualTo("<Stories>"));
            Assert.That(sections[0].Changes[1].All(t => t.Link == null), Is.True);
            var secondPageJson = await File.ReadAllTextAsync(Path.Combine(outputDirectory, "RELEASE-NOTES.1.json"));
            var secondPage = JsonSerializer.Deserialize<ReleaseNotesPage>(secondPageJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            Assert.That(secondPage.Versions.Length, Is.EqualTo(2));
            Assert.That(secondPage.CurrentPageIndex, Is.EqualTo(1));

            using var provider = new PhysicalFileProvider(dir);
            await using var host = new TestHost(services =>
            {
                services.AddSingleton(sp =>
                {
                    var assets = new WebAssets(sp);
                    typeof(WebAssets).GetField("_FileProvider", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(assets, provider);
                    return assets;
                }).AddHotKeys2();
            });
            using var ctx = new BunitContext();
            ctx.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
            ctx.RenderTree.Add<CascadingValue<BlazingStoryApp>>(p => p.Add(p => p.Value, new BlazingStoryApp()));
            var cut = ctx.Render<ReleaseNotesPanel>();
            Assert.That((await cut.Instance.LoadPageAsync(0)).CurrentPageIndex, Is.Zero);
            Assert.That((await cut.Instance.LoadPageAsync(99)).CurrentPageIndex, Is.Zero);
            cut.WaitForAssertion(() =>
            {
                Assert.That(cut.Find("code").TextContent, Is.EqualTo("<Stories>"));
                Assert.That(ctx.Services.GetRequiredService<NavigationManager>().Uri, Does.Contain("releaseNotesPage=1"));
            });
            Assert.That(cut.FindAll("script"), Is.Empty);
            Assert.That(cut.FindAll("a").Select(a => a.GetAttribute("href")), Is.EqualTo(new[]
            {
                "https://github.com/jsakamoto/BlazingStory/issues/78",
                "https://github.com/jsakamoto/BlazingStory/pull/152",
                "https://github.com/WimVdSElia"
            }));
            Assert.That(cut.FindAll("a").All(a => a.GetAttribute("rel") == "noopener noreferrer" && a.GetAttribute("target") == "_blank"), Is.True);
            var avatar = cut.Find("img");
            Assert.That(avatar.ClassList, Does.Contain("contributor-avatar"));
            Assert.That(avatar.GetAttribute("width"), Is.EqualTo("32"));
            Assert.That(avatar.GetAttribute("height"), Is.EqualTo("32"));
            Assert.That(avatar.GetAttribute("loading"), Is.EqualTo("lazy"));
            Assert.That(cut.Find("li").TextContent, Does.Contain("<script>unsafe</script>"));
            Assert.That(cut.Find("select").ChildElementCount, Is.EqualTo(2));
        }
        finally { Directory.Delete(dir, true); }
    }

    [TestCase("user", true)]
    [TestCase("user-name", true)]
    [TestCase("-user", false)]
    [TestCase("user-", false)]
    [TestCase("user--name", false)]
    [TestCase("user/name", false)]
    [TestCase("user_name", false)]
    [TestCase("abcdefghijklmnopqrstuvwxyzabcdefghijklmn", false)]
    public void ValidateLogin(string login, bool valid) =>
        Assert.That(new ReleaseNoteToken("user", "@" + login, login).Link != null, Is.EqualTo(valid));

    [TestCase("12/../../other")]
    [TestCase("12?x=y")]
    [TestCase("")]
    public void RejectInvalidIssueNumbers(string number) =>
        Assert.That(new ReleaseNoteToken("issue", "Issue", number).Link, Is.Null);

    [TestCase("http://localhost/?path=/settings/release-notes", 0)]
    [TestCase("http://localhost/?path=/settings/release-notes&releaseNotesPage=1", 0)]
    [TestCase("http://localhost/?path=/settings/release-notes&releaseNotesPage=6", 5)]
    [TestCase("http://localhost/?path=/settings/release-notes&releaseNotesPage=0", 0)]
    [TestCase("http://localhost/?path=/settings/release-notes&releaseNotesPage=invalid", 0)]
    public void GetPageFromUrl(string url, int pageIndex)
    {
        var uri = new Uri(url);
        Assert.That(ReleaseNotesPanel.GetPageIndex(uri), Is.EqualTo(pageIndex));
    }
}
