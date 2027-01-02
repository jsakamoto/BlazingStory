using BlazingStory.Abstractions;
using BlazingStory.Internals.Models;
using BlazingStory.ToolKit.JSInterop;
using Microsoft.JSInterop;

namespace BlazingStory.Internals.Services.Navigation;

public class NavigationHistory
{
    private const int MAX_HISTORY_ITEMS = 8;

    private readonly IJSRuntime _JSRuntime;

    private LinkedList<NavigationListItem> _HistoryItems = new();

    private const string StorageKey = "SideBar.NavigationHistory";

    private bool _Initialized = false;

    internal NavigationHistory(IJSRuntime jsRuntime)
    {
        this._JSRuntime = jsRuntime;
    }

    private async ValueTask EnsureInitializeAsync()
    {
        if (this._Initialized) return;
        this._Initialized = true;
        this._HistoryItems = await this._JSRuntime.LoadObjectFromLocalStorageAsync(StorageKey, new LinkedList<NavigationListItem>());
    }

    internal async ValueTask<IEnumerable<NavigationListItem>> GetItemsAsync()
    {
        await this.EnsureInitializeAsync();
        return this._HistoryItems;
    }

    internal async ValueTask AddAsync(NavigationTreeItem active)
    {
        if (!active.IsPage) return;

        await this.EnsureInitializeAsync();

        // A story is listed as its component, and opens the first page of the component.
        var isStory = active.Type == NavigationItemType.Story;
        var listedItem = isStory ? active.Parent! : active;
        var historyItem = new NavigationListItem
        {
            Id = Enumerable.Range(0, int.MaxValue).First(n => this._HistoryItems.All(item => item.Id != n)),
            Caption = listedItem.Caption,
            Type = active.Type,
            NavigationPath = isStory ? listedItem.SubItems.First(item => item.Type is NavigationItemType.Docs or NavigationItemType.Story).NavigationPath : active.NavigationPath,
            Segments = listedItem.PathSegments
        };

        if (historyItem.Equals(this._HistoryItems.FirstOrDefault())) return;

        while (this._HistoryItems.Count >= MAX_HISTORY_ITEMS) this._HistoryItems.RemoveLast();
        this._HistoryItems.AddFirst(historyItem);

        await this._JSRuntime.SaveObjectToLocalStorageAsync(StorageKey, this._HistoryItems);
    }

    internal async ValueTask ClearAsync()
    {
        await this.EnsureInitializeAsync();
        this._HistoryItems.Clear();
        await this._JSRuntime.SaveObjectToLocalStorageAsync(StorageKey, this._HistoryItems);
    }
}
