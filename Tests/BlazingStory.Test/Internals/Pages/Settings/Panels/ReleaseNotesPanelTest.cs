using System.IO.Pipelines;
using System.Text.Json;
using BlazingStory.Components;
using BlazingStory.Internals.Pages.Settings.Panels;
using BlazingStory.Internals.Services;
using BlazingStory.Test._Fixtures;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using NSubstitute;
using Toolbelt;
using Toolbelt.Blazor.Extensions.DependencyInjection;
using Toolbelt.Diagnostics;

namespace BlazingStory.Test.Internals.Pages.Settings.Panels;

internal class ReleaseNotesPanelTest
{
    [Test]
    public async Task GenerateReleaseNotesAst_Test()
    {
        // Given
        const string nonLocalReferences = "PR #12 in Toolbelt.Blazor.SplitContainer, PR other/repo#3, Issue #12oops, and @bad_login";
        using var workDir = new WorkDirectory();
        File.WriteAllText(Path.Combine(workDir, "notes.txt"), $"""
            v.21
            - Added `<Stories>` and "\" (Issue #78, PR #158 contributed by @dibble-james)
            - {nonLocalReferences}

            {string.Join('\n', Enumerable.Range(1, 20).Reverse().Select(n => $"v.{n}\n- Change"))}
            """);
        var targetsPath = Path.Combine(FileIO.FindContainerDirToAncestor("*.slnx"), "build", "ReleaseNotesAst.targets");
        File.WriteAllText(Path.Combine(workDir, "test.proj"), $"""
            <Project>
              <Import Project="{targetsPath}" />
              <Target Name="Run">
                <_BS_GenerateReleaseNotesAst InputFile="notes.txt" OutputDirectory="out" />
              </Target>
            </Project>
            """);

        async ValueTask<(ReleaseNotesPage Page, DateTime Timestamp)[]> RunTaskAsync()
        {
            using var msbuild = XProcess.Start("dotnet", "msbuild test.proj -t:Run", workDir);
            await msbuild.WaitForExitAsync();
            msbuild.ExitCode.Is(0, message: msbuild.Output);
            return [.. Directory.GetFiles(Path.Combine(workDir, "out")).Order().Select(path => (
                JsonSerializer.Deserialize<ReleaseNotesPage>(File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web))!,
                File.GetLastWriteTimeUtc(path)))];
        }

        // When
        var outputs = await RunTaskAsync();

        // Then
        outputs.Select(o => (o.Page.CurrentPageIndex, o.Page.TotalPageCount, o.Page.Versions.Length)).Is((0, 2, 20), (1, 2, 1));
        outputs.SelectMany(o => o.Page.Versions).Select(v => v.Title).Is(Enumerable.Range(1, 21).Reverse().Select(n => $"v.{n}"));

        var changes = outputs[0].Page.Versions[0].Changes;
        changes.Length.Is(2);
        changes[0].Is(
            new("text", "Added ", ""),
            new("code", "<Stories>", ""),
            new("text", " and \"\\\" (", ""),
            new("issue", "Issue #78", "78"),
            new("text", ", ", ""),
            new("pr", "PR #158", "158"),
            new("text", " contributed by ", ""),
            new("user", "@dibble-james", "dibble-james"),
            new("text", ")", ""));
        changes[1].All(token => token.Type == "text").IsTrue();
        string.Concat(changes[1].Select(token => token.Text)).Is(nonLocalReferences);

        // An unchanged file is not written again.
        (await RunTaskAsync()).Select(o => o.Timestamp).Is(outputs.Select(o => o.Timestamp));
    }

    private static Stream CreatePageStream(int pageIndex, params ReleaseNoteToken[] change) =>
        new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new ReleaseNotesPage([new($"v.{pageIndex + 1}", [change])], TotalPageCount: 3, pageIndex)));

    /// <summary>Creates a host that serves three pages of release notes, "v.1" to "v.3".</summary>
    private static TestHost CreateHost(Func<int, Stream>? openPage = null)
    {
        var fileProvider = Substitute.For<IFileProvider>();
        fileProvider.GetFileInfo(Arg.Any<string>()).Returns(call => new NotFoundFileInfo(call.Arg<string>()));
        for (var i = 0; i < 3; i++)
        {
            var pageIndex = i;
            var fileInfo = Substitute.For<IFileInfo>();
            fileInfo.CreateReadStream().Returns(_ => openPage?.Invoke(pageIndex) ?? CreatePageStream(pageIndex));
            fileProvider.GetFileInfo($"_content/BlazingStory/RELEASE-NOTES.{pageIndex}.json").Returns(fileInfo);
        }

        return new TestHost(services => services.AddHotKeys2().AddScoped(sp =>
        {
            var webAssets = new WebAssets(sp);
            webAssets.AsDynamic()._FileProvider = fileProvider;
            return webAssets;
        }));
    }

    private static (IRenderedComponent<ReleaseNotesPanel> Cut, BunitNavigationManager NavigationManager) Render(TestHost host, BunitContext ctx, string query = "")
    {
        ctx.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
        ctx.RenderTree.Add<CascadingValue<BlazingStoryApp>>(p => p.Add(p => p.Value, new BlazingStoryApp()));
        var navigationManager = ctx.Services.GetRequiredService<BunitNavigationManager>();
        navigationManager.NavigateTo("?path=/settings/release-notes" + query);
        return (ctx.Render<ReleaseNotesPanel>(), navigationManager);
    }

    [Test]
    public async Task Render_Tokens_Test()
    {
        // Given
        await using var host = CreateHost(pageIndex => CreatePageStream(pageIndex,
            new("text", "<script>unsafe</script>", ""),
            new("code", "<Stories>", ""),
            new("issue", "Issue #78", "78"),
            new("pr", "PR #158", "158"),
            new("user", "@dibble-james", "dibble-james")));
        using var ctx = new BunitContext();

        // When
        var (cut, _) = Render(host, ctx);

        // Then
        cut.FindAll("script").Count.Is(0);
        cut.Find("li").TextContent.Contains("<script>unsafe</script>").IsTrue();
        cut.Find("code").TextContent.Is("<Stories>");
        cut.FindAll("a[target='_blank'][rel='noopener noreferrer']").Select(a => $"{a.TextContent.Trim()} | {a.GetAttribute("href")}").Is(
            "Issue #78 | https://github.com/jsakamoto/BlazingStory/issues/78",
            "PR #158 | https://github.com/jsakamoto/BlazingStory/pull/158",
            "@dibble-james | https://github.com/dibble-james");
        cut.Find("a img").GetAttribute("src").Is("https://github.com/dibble-james.png?size=64");
    }

    [TestCase("", 1)]
    [TestCase("&page=2", 2)]
    [TestCase("&page=0", 1)]
    [TestCase("&page=invalid", 1)]
    [TestCase("&page=99", 1)]
    public async Task Render_PageInUrl_Test(string query, int expectedPage)
    {
        // Given
        await using var host = CreateHost();
        using var ctx = new BunitContext();

        // When
        var (cut, navigationManager) = Render(host, ctx, query);

        // Then: the URL is corrected without adding a browser history entry.
        cut.Find("h3").TextContent.Is($"v.{expectedPage}");
        navigationManager.Uri.EndsWith($"&page={expectedPage}").IsTrue(message: navigationManager.Uri);
        navigationManager.History.Count.Is(1);
    }

    [Test]
    public async Task Navigate_Test()
    {
        // Given
        await using var host = CreateHost();
        using var ctx = new BunitContext();
        var (cut, navigationManager) = Render(host, ctx);

        // The version, the page number in the URL, the number of browser history entries, and the disabled buttons
        string GetState() => string.Join(" | ", [
            cut.Find("h3").TextContent,
            navigationManager.Uri.Split('&').Last(),
            navigationManager.History.Count,
            .. cut.FindAll("button:disabled").Select(button => button.TextContent.Contains("Next") ? "Next" : "Previous")]);

        GetState().Is("v.1 | page=1 | 1 | Previous");

        // When, Then
        await cut.Find("button:last-child").ClickAsync();
        GetState().Is("v.2 | page=2 | 2");

        await cut.Find("select").ChangeAsync("3");
        GetState().Is("v.3 | page=3 | 3 | Next");

        await cut.Find("button:first-child").ClickAsync();
        GetState().Is("v.2 | page=2 | 4");

        // The URL changes from the outside, such as by the back button of the browser.
        navigationManager.NavigateTo("?path=/settings/release-notes&page=1");
        cut.WaitForAssertion(() => GetState().Is("v.1 | page=1 | 5 | Previous"));
    }

    [Test]
    public async Task Navigate_OlderLoadFinishesLast_KeepsLatestPage_Test()
    {
        // Given: page 2 stays loading until its content is written to the pipe.
        var pipe = new Pipe();
        await using var host = CreateHost(pageIndex => pageIndex == 1 ? pipe.Reader.AsStream() : CreatePageStream(pageIndex));
        using var ctx = new BunitContext();
        var (cut, navigationManager) = Render(host, ctx);

        // When
        var olderLoad = cut.Find("select").ChangeAsync("2");
        await cut.Find("select").ChangeAsync("3");
        await CreatePageStream(1).CopyToAsync(pipe.Writer.AsStream());
        await pipe.Writer.CompleteAsync();
        await olderLoad;

        // Then
        cut.Find("h3").TextContent.Is("v.3");
        navigationManager.Uri.EndsWith("&page=3").IsTrue(message: navigationManager.Uri);
    }

    [Test]
    public async Task Navigate_DisposedWhileLoading_KeepsUrl_Test()
    {
        // Given: page 2 stays loading until its content is written to the pipe.
        var pipe = new Pipe();
        await using var host = CreateHost(pageIndex => pageIndex == 1 ? pipe.Reader.AsStream() : CreatePageStream(pageIndex));
        using var ctx = new BunitContext();
        var (cut, navigationManager) = Render(host, ctx);

        // When
        var load = cut.Find("select").ChangeAsync("2");
        await ctx.DisposeComponentsAsync();
        navigationManager.NavigateTo("?path=/settings/about");
        await CreatePageStream(1).CopyToAsync(pipe.Writer.AsStream());
        await pipe.Writer.CompleteAsync();
        await load;

        // Then
        navigationManager.Uri.Is("http://localhost/?path=/settings/about");
    }

    [TestCase("issue", "")]
    [TestCase("issue", "12/../../other")]
    [TestCase("user", "")]
    [TestCase("user", "-user")]
    [TestCase("user", "user-")]
    [TestCase("user", "user--name")]
    [TestCase("user", "user/name")]
    [TestCase("user", "abcdefghijklmnopqrstuvwxyzabcdefghijklmn")] // 40 characters
    public void Link_InvalidValue_Test(string type, string value)
    {
        new ReleaseNoteToken(type, "", value).Link.IsNull();
    }

    [Test]
    public async Task Navigate_LoadFails_ErrorBoundaryShowsIt_Test()
    {
        // Given
        await using var host = CreateHost(pageIndex => pageIndex == 1 ? throw new IOException("Broken page.") : CreatePageStream(pageIndex));
        using var ctx = new BunitContext();
        ctx.RenderTree.Add<CascadingValue<IServiceProvider>>(p => p.Add(p => p.Value, host.Services));
        ctx.RenderTree.Add<CascadingValue<BlazingStoryApp>>(p => p.Add(p => p.Value, new BlazingStoryApp()));
        var cut = ctx.Render<ErrorBoundary>(p => p
            .Add(p => p.ErrorContent, exception => exception.Message)
            .AddChildContent<ReleaseNotesPanel>());

        // When: the URL changes from the outside, such as by the back button of the browser.
        ctx.Services.GetRequiredService<BunitNavigationManager>().NavigateTo("?path=/settings/release-notes&page=2");

        // Then
        cut.WaitForAssertion(() => cut.Markup.Is("Broken page."));
    }
}
