using BlazingStory.Abstractions;
using System.Diagnostics.CodeAnalysis;
using BlazingStory.Internals.Models;
using BlazingStory.Types;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazingStory.Internals.Services.Navigation;

/// <summary>
/// Manages navigation state, history, and search across stories, docs, and custom pages.
/// </summary>
internal class NavigationService
{
    private readonly NavigationManager _NavigationManager;

    private readonly NavigationHistory _NavigationHistory;

    private readonly TaskCompletionSource<NavigationTreeItem> _RootCompletionSource = new();

    /// <summary>
    /// Gets the root item of the currently built navigation tree.
    /// </summary>
    public Task<NavigationTreeItem> GetRootAsync() => this._RootCompletionSource.Task;

    /// <summary>
    /// Gets the filters of the navigation tree. A page is shown only when every filter returns <see langword="true"/> for it.
    /// Call <see cref="ApplyFilters"/> after a change of this list or of the result of a filter.
    /// </summary>
    internal List<Func<INavigationItem, bool>> Filters { get; } = [];

    /// <summary>
    /// Gets or sets the query parameters that the links to stories, Docs pages, and custom pages keep (ex. "tags=beta").
    /// </summary>
    internal string KeptQuery { get; set; } = "";

    private NavigationTreeItem _Root = new();

    private NavigationTreeItem? _LastNavigated = null;

    private bool _LastNavigatedWasunknown = false;

    private int _SearchResultSequence = 0;

    public NavigationService(NavigationManager navigationManager, IJSRuntime jsRuntime)
    {
        this._NavigationManager = navigationManager;
        this._NavigationHistory = new(jsRuntime);
    }

    /// <summary>
    /// Builds the navigation tree from story containers and custom page containers and stores it in <see cref="_Root"/>.
    /// </summary>
    /// <param name="storyContainers">Story containers to include in the navigation tree.</param>
    /// <param name="customPageContainers">Custom page containers to include in the navigation tree.</param>
    /// <param name="customOrderings">Custom ordering rules for navigation tree items, or <c>null</c> for default ordering.</param>
    /// <param name="expandedNavigationPath">Navigation path of the item that should be expanded, or <c>null</c> to expand none.</param>
    internal NavigationTreeItem BuildNavigationTree(IEnumerable<StoryContainer> storyContainers, IEnumerable<CustomPageContainer> customPageContainers, IList<NavigationTreeOrderEntry>? customOrderings, string? expandedNavigationPath)
    {
        this._Root = new NavigationTreeBuilder().Build(storyContainers, customPageContainers, customOrderings, expandedNavigationPath);
        this._RootCompletionSource.TrySetResult(this._Root);
        return this._Root;
    }

    /// <summary>
    /// Updates which items of the navigation tree are hidden, according to <see cref="Filters"/>.
    /// </summary>
    internal void ApplyFilters() => this._Root.ApplyFilter(item => this.Filters.All(filter => filter(item)));

    /// <summary>
    /// Returns the URL for navigating to the specified navigation item.
    /// </summary>
    /// <param name="item">The navigation item to get the URL for.</param>
    internal string GetNavigationUrl(INavigationPath item) => "./?path=" + item.NavigationPath + (this.KeptQuery == "" ? "" : "&" + this.KeptQuery);

    /// <summary>
    /// Navigates the browser to the specified navigation item.
    /// </summary>
    /// <param name="item">The navigation item to navigate to.</param>
    internal void NavigateTo(INavigationPath item)
    {
        this._NavigationManager.NavigateTo(this.GetNavigationUrl(item));
    }

    /// <summary>
    /// Navigates to the first available story if no active navigation item matches the current route.
    /// </summary>
    /// <param name="routeData">The current route data used to determine the active item.</param>
    internal void NavigateToDefaultStory(QueryRouteData? routeData)
    {
        if (this.TryGetActiveNavigationItem(routeData, out var _, out var storyItems)) return;

        // Open a hidden page only when every page is hidden, so that the page is not empty.
        var firstStory = storyItems.FirstOrDefault(item => !item.Hidden) ?? storyItems.FirstOrDefault();
        if (firstStory == null) return;

        this._Root.EnsureExpandedTo(firstStory);
        this.NavigateTo(firstStory);
    }

    /// <summary>
    /// Tries to find the active navigation item matching the current route and returns all navigatable items.
    /// </summary>
    /// <param name="routeData">The current route data used to match the active item.</param>
    /// <param name="activeItem">The matched active navigation item, or <c>null</c> if none matched.</param>
    /// <param name="navigatableItems">All navigatable items (stories, docs, and custom pages) in the tree.</param>
    internal bool TryGetActiveNavigationItem(QueryRouteData? routeData, [NotNullWhen(true)] out NavigationTreeItem? activeItem, out IEnumerable<NavigationTreeItem> navigatableItems)
    {
        activeItem = null;
        navigatableItems = this._Root.EnumAll()
            .Where(item => item.IsPage)
            .ToArray();

        var navigationPath = routeData?.Path;
        if (string.IsNullOrEmpty(navigationPath)) return false;

        activeItem = navigatableItems.FirstOrDefault(item => item.NavigationPath == navigationPath);
        if (activeItem == null) return false;

        return true;
    }

    /// <summary>
    /// Navigates to the first story or docs item in the next or previous component relative to the currently active item.
    /// </summary>
    /// <param name="routeData">The current route data used to determine the active item.</param>
    /// <param name="navigateToNext"><c>true</c> to navigate to the next component; <c>false</c> for the previous.</param>
    internal void NavigateToNextComponentItem(QueryRouteData? routeData, bool navigateToNext)
    {
        if (!this.TryGetActiveNavigationItem(routeData, out var activeItem, out var _)) return;
        var allComponents = this._Root.EnumAll().Where(item => item.Type is NavigationItemType.Component).ToList();
        this.NavigateToNextVisible(allComponents, allComponents.FindIndex(item => item.EnumAll().Contains(activeItem)), navigateToNext);
    }

    /// <summary>
    /// Navigates to the next or previous docs, story, or custom page item relative to the currently active item.
    /// </summary>
    /// <param name="routeData">The current route data used to determine the active item.</param>
    /// <param name="navigateToNext"><c>true</c> to navigate to the next item; <c>false</c> for the previous.</param>
    internal void NavigateToNextDocsOrStory(QueryRouteData? routeData, bool navigateToNext)
    {
        if (!this.TryGetActiveNavigationItem(routeData, out var activeItem, out var navigatableItems)) return;
        var allItems = navigatableItems.ToList();
        this.NavigateToNextVisible(allItems, allItems.IndexOf(activeItem), navigateToNext);
    }

    // The active item itself may be hidden, so the caller passes all items, including the hidden ones.
    private void NavigateToNextVisible(List<NavigationTreeItem> items, int index, bool navigateToNext)
    {
        var step = navigateToNext ? +1 : -1;
        do { index += step; } while (0 <= index && index < items.Count && items[index].Hidden);
        if (0 <= index && index < items.Count) this.NavigateTo(items[index].GetFirstPage());
    }

    /// <summary>
    /// Marks that the last visited navigation path did not match any known item.
    /// </summary>
    internal void NotifyLastVisitedWasUnknown()
    {
        this._LastNavigatedWasunknown = true;
    }

    /// <summary>
    /// Navigates back to the last successfully visited item, or to the default story if none is recorded.
    /// </summary>
    internal void BackToLastNavigated()
    {
        if (!this._LastNavigatedWasunknown)
        {
            if (this._LastNavigated != null)
            {
                this.NavigateTo(this._LastNavigated);
            }
            else
            {
                this.NavigateToDefaultStory(null);
            }
        }
    }

    /// <summary>
    /// Returns the list of recently visited navigation items from history.
    /// </summary>
    internal async ValueTask<IEnumerable<NavigationListItem>> GetHistoryItemsAsync()
    {
        var historyItems = await this._NavigationHistory.GetItemsAsync();
        foreach (var historyItem in historyItems.Where(historyItem => historyItem.Item == null))
        {
            // A history item of a story shows its component, and its navigation path is the one of the first Docs or story.
            var treeItem = this._Root.EnumAll().FirstOrDefault(item => item.NavigationPath == historyItem.NavigationPath);
            historyItem.Item = historyItem.Type == NavigationItemType.Story ? treeItem?.Parent : treeItem;
        }
        return historyItems;
    }

    /// <summary>
    /// Records the specified navigation item as the most recently visited and adds it to history.
    /// </summary>
    /// <param name="active">The navigation item that was just visited.</param>
    internal async ValueTask AddHistoryAsync(NavigationTreeItem active)
    {
        this._LastNavigated = active;
        await this._NavigationHistory.AddAsync(this._Root, active);
    }

    /// <summary>
    /// Clears all navigation history.
    /// </summary>
    internal async ValueTask ClearHistoryAsync()
    {
        await this._NavigationHistory.ClearAsync();
    }

    /// <summary>
    /// Searches all navigatable items for entries whose caption contains any of the specified keywords.
    /// </summary>
    /// <param name="keywords">The keywords to search for, or <c>null</c> to return no results.</param>
    internal IEnumerable<NavigationListItem> Search(IEnumerable<string>? keywords)
    {
        if (keywords == null || keywords.Where(word => !string.IsNullOrEmpty(word)).Any() == false) return Enumerable.Empty<NavigationListItem>();
        var results = new List<NavigationListItem>();
        this.SearchCore(this._Root, keywords, results);
        return results;
    }

    private void SearchCore(NavigationTreeItem item, IEnumerable<string> keywords, List<NavigationListItem> results)
    {
        if (item.Hidden) return;

        if (item.IsPage || item.Type is NavigationItemType.Component)
        {
            if (keywords.Any(word => item.Caption.Contains(word, StringComparison.InvariantCultureIgnoreCase)))
            {
                results.Add(NavigationListItem.CreateFrom(this._SearchResultSequence++, item));
                return;
            }
        }

        foreach (var subItem in item.SubItems)
        {
            this.SearchCore(subItem, keywords, results);
        }
    }
}
