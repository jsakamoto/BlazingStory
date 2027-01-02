using BlazingStory.Abstractions;
using BlazingStory.Internals.Models;
using BlazingStory.Internals.Services.Navigation;
using BlazingStory.Test._Fixtures;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace BlazingStory.Test.Internals.Services.Navigation;

internal class NavigationServiceTest
{
    [Test]
    public async Task Search_with_Empty_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        // When / Then
        navService.Search(null).Any().IsFalse();
        navService.Search(new[] { "" }).Any().IsFalse();
    }

    [Test]
    public async Task Search_Hit_by_Caption_with_Single_Word_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        // When
        var searchResults = navService.Search(new[] { "Def" });

        // Then
        searchResults.Dump().Is("Story | Default Button | Examples/Button");
    }

    [Test]
    public async Task Search_Hit_by_Caption_with_MultiWord_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        // When
        var searchResults = navService.Search(new[] { "lec", "def" }); // NOTE: "def" should match "Default" (ignore case).

        // Then
        searchResults.Dump().Is(
            "Story | Default Button | Examples/Button",
            "Component | Select | Examples");
    }

    [Test]
    public async Task Search_Hit_by_Caption_of_Component_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        // When
        var searchResults = navService.Search(new[] { "button" });

        // Then
        searchResults.Dump().Is("Component | Button | Examples");
    }

    [Test]
    public async Task NavigateToNextComponentItem_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        navService.NavigateToNextComponentItem(new("story", "examples-button--default-button"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-select--docs");

        navService.NavigateToNextComponentItem(new("docs", "examples-select--docs"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-select--docs");
    }

    [Test]
    public async Task NavigateToPrevComponentItem_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        navService.NavigateToNextComponentItem(new("docs", "examples-select--docs"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-button--docs");

        navService.NavigateToNextComponentItem(new("story", "examples-button--primary-button"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-button--docs");
    }

    [Test]
    public async Task NavigateToNextDocsOrStory_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        navService.NavigateToNextDocsOrStory(new("docs", "examples-button--docs"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--default-button");

        navService.NavigateToNextDocsOrStory(new("story", "examples-button--default-button"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");

        navService.NavigateToNextDocsOrStory(new("story", "examples-button--primary-button"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-select--docs");

        navService.NavigateToNextDocsOrStory(new("docs", "examples-select--docs"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/story/examples-select--select");

        navService.NavigateToNextDocsOrStory(new("story", "examples-select--select"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/story/examples-select--select");
    }

    [Test]
    public async Task NavigateToPrevDocsOrStory_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);

        navService.NavigateToNextDocsOrStory(new("story", "examples-select--select"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-select--docs");

        navService.NavigateToNextDocsOrStory(new("docs", "examples-select--docs"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");

        navService.NavigateToNextDocsOrStory(new("story", "examples-button--primary-button"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--default-button");

        navService.NavigateToNextDocsOrStory(new("story", "examples-button--default-button"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-button--docs");

        navService.NavigateToNextDocsOrStory(new("docs", "examples-button--docs"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/docs/examples-button--docs");
    }

    [Test]
    public async Task NavigateToDefaultStory_SkipsHiddenItems_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), TestHelper.GetExampleCustomPages1(host.Services), []);

        // When / Then: the first visible page is opened.
        navService.Filters.Add(item => item.Tags.Contains("new"));
        navService.ApplyFilters();
        navService.NavigateToDefaultStory(null);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");

        // The first page is opened when every page is hidden.
        navService.Filters.Add(_ => false);
        navService.ApplyFilters();
        navService.NavigateToDefaultStory(null);
        navMan.Uri.Is("http://localhost/?path=/custom/welcome");
    }

    [Test]
    public async Task ApplyFilters_HidesItemsWithNoVisiblePage_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        var root = navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), TestHelper.GetExampleCustomPages1(host.Services), []);
        string[] getVisibleCaptions() => [.. root.EnumAll().Skip(1).Where(item => !item.Hidden).Select(item => item.Caption)];

        // When / Then: a page must match all of the filters.
        navService.Filters.Add(item => item.Tags.Contains("beta"));
        navService.ApplyFilters();
        getVisibleCaptions().Is("Examples", "Button", "Docs", "Default Button");

        navService.Filters.Add(item => item.Type is NavigationItemType.Docs or NavigationItemType.CustomPage);
        navService.ApplyFilters();
        getVisibleCaptions().Is("Examples", "Button", "Docs");

        navService.Filters.RemoveAt(0);
        navService.ApplyFilters();
        getVisibleCaptions().Is("Welcome", "Examples", "Getting Started", "Button", "Docs", "Select", "Docs");

        navService.Filters.Add(_ => false);
        navService.ApplyFilters();
        root.Hidden.IsTrue();

        navService.Filters.Clear();
        navService.ApplyFilters();
        root.EnumAll().Any(item => item.Hidden).IsFalse();
    }

    [Test]
    public async Task Search_SkipsHiddenItems_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);
        navService.Filters.Add(item => item.Tags.Contains("new"));
        navService.ApplyFilters();

        // When / Then
        navService.Search(["def", "prim", "select"]).Dump().Is("Story | Primary Button | Examples/Button");

        // The Docs page of the component is hidden, so the result opens the first visible story.
        navService.Search(["button"]).Single().NavigationPath.Is("/story/examples-button--primary-button");
    }

    [Test]
    public async Task NavigateToNext_SkipsHiddenItems_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);
        navService.Filters.Add(item => item.Type == NavigationItemType.Story && !item.Tags.Contains("beta"));
        navService.ApplyFilters();

        // When / Then: the current item itself is hidden.
        navService.NavigateToNextDocsOrStory(new("docs", "examples-button--docs"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");

        navService.NavigateToNextDocsOrStory(new("story", "examples-button--primary-button"), navigateToNext: true);
        navMan.Uri.Is("http://localhost/?path=/story/examples-select--select");

        navService.NavigateToNextComponentItem(new("story", "examples-select--select"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");

        // There is no visible item before this one.
        navService.NavigateToNextDocsOrStory(new("story", "examples-button--primary-button"), navigateToNext: false);
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");
    }

    [Test]
    public async Task AddHistory_Test()
    {
        // Given
        await using var host = new TestHost();
        var navService = host.Services.GetRequiredService<NavigationService>();
        var root = navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), TestHelper.GetExampleCustomPages1(host.Services), []);
        NavigationTreeItem getItem(string path) => root.EnumAll().Single(item => item.NavigationPath == path);

        // When
        await navService.AddHistoryAsync(getItem("/custom/welcome"));
        await navService.AddHistoryAsync(getItem("/docs/examples-select--docs"));
        await navService.AddHistoryAsync(getItem("/story/examples-button--default-button"));
        await navService.AddHistoryAsync(getItem("/story/examples-button--primary-button"));

        // Then: the stories of a component make one item, which shows the component and opens its first page.
        (await navService.GetHistoryItemsAsync())
            .Select(item => $"{item.Type} | {string.Join('/', item.Segments)} | {item.Caption} | {item.NavigationPath} | {item.Item?.Caption}")
            .Is("Story | Examples | Button | /docs/examples-button--docs | Button",
                "Docs | Examples/Select | Docs | /docs/examples-select--docs | Docs",
                "CustomPage |  | Welcome | /custom/welcome | Welcome");
    }

    [Test]
    public async Task BackToLastNavigated_Test()
    {
        // Given
        await using var host = new TestHost();
        var navMan = host.Services.GetRequiredService<NavigationManager>();
        var navService = host.Services.GetRequiredService<NavigationService>();
        var root = navService.BuildNavigationTree(TestHelper.GetExampleStories1(host.Services), [], []);
        var initialUri = navMan.Uri;

        // When / Then: it stays when the last story was unknown.
        navService.NotifyLastVisitedWasUnknown();
        navService.BackToLastNavigated();
        navMan.Uri.Is(initialUri);

        // When / Then: an existing story was opened after that.
        await navService.AddHistoryAsync(root.EnumAll().Single(item => item.NavigationPath == "/story/examples-button--primary-button"));
        navService.BackToLastNavigated();
        navMan.Uri.Is("http://localhost/?path=/story/examples-button--primary-button");
    }
}
