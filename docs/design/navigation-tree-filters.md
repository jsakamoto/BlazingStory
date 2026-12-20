# Filters of the Navigation Tree

This document explains how the sidebar shows only a part of the navigation tree. Read it before you
change `NavigationService`, `NavigationTreeItem`, or `TagFilter.razor`, or before you add another filter.

## How it works

`NavigationService` builds one tree of `NavigationTreeItem` at startup, and this tree never loses an item.
`NavigationService.Filters` is a list of functions that take an `INavigationItem` and return whether to
show it. `NavigationService.ApplyFilters` calls them for each page (a Docs page, a story, or a custom page).
A page is shown only when every function returns `true`. A folder or a component is hidden when no page
under it is shown.

The result is the `Hidden` flag of each item. The code that shows or moves between items skips the hidden
ones. This covers the navigation tree, the search, the keyboard commands for the previous and next
story or component, and the first page that opens when the URL has no path. That first page is a hidden
one only when every page is hidden, so that the screen does not stay empty. The code that needs all the
items ignores the flag. This covers the current page, the
history, and the story index for JavaScript.

## Why a flag and not a filtered copy of the tree

- The current page can be hidden. The toolbar badges and the keyboard commands still need its item and
  its position among the other items.
- Each item holds its own expanded state, and some code compares items by reference. A copy would need
  extra code to keep both trees in step.

## The tag filter

`TagFilter.razor` adds one function to the list. It follows the rule of Storybook. A page is shown when
all of these are true.

- It has none of the excluded tags. If "Documentation" is excluded, it is not a Docs page or a custom page.
- If "Documentation" is included, it is a Docs page or a custom page.
- If some tags are included, it has at least one of them.

The selection is a dictionary from a key to its `CheckState` (`Included` or `Excluded`). A key is a tag
name or `$docs` for "Documentation". An unchecked key is not in the dictionary. Only the URL writes an
excluded key with "!" in front, such as `!beta` and `!$docs`, as the URL of Storybook does. A tag cannot
start with "!", because "!" in the `Tags` parameter removes a tag.

The menu stays open when an item is clicked, as in Storybook, because `TagFilter` sets
`CloseOnClick="false"` on its `PopupMenu`. Each tag is a `CheckMenuItem`, and its `State` parameter
takes the same `CheckState`.

The selection is kept in the `tags` query parameter of the URL, such as `?path=/story/...&tags=beta,!new`, so
that a reload or a shared link shows the same filter. The keys are joined with ",", because a tag cannot have
",". `TagFilter` reads the parameter only when it starts. Tags in it that no story has now are ignored,
because the menu could not show them. When the selection changes, `TagFilter` replaces the URL of the
current page, and sets `NavigationService.KeptQuery`. `GetNavigationUrl` adds this to every link to a
story, a Docs page, or a custom page, so the parameter stays after a move in the sidebar.

The URL and the filter can still differ. A page that is opened in another way, such as the About page,
has no `tags` parameter, while the filter stays. Storybook has the same gap. The back button of the
browser does not change the filter either.

## How to add another filter

Add a function to `NavigationService.Filters`, and call `ApplyFilters` each time its result may change. Then
re-render `SideBar`. The function takes the public `INavigationItem`, so the same list could also
hold filters from addons. There is no API for addons yet.
