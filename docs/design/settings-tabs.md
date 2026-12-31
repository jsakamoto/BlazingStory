# Settings Tabs of Addons

This document explains how an addon adds a tab to the settings page (`?path=/settings/...`), and how the
"MCP Server" tab of the BlazingStory.McpServer package works. Read it before you change `SettingsPage.razor`,
`SettingsMenu.razor`, `AddSettingsTab` of `IAddonBuilder`, or `McpServerSettingsTab.razor`.

## How it works

The settings page has three built-in tabs, which are About, Release notes, and Keyboard shortcuts. An addon adds
one more tab with `IAddonBuilder.AddSettingsTab`. It gives a component, a name for the URL, and a caption.

- `SettingsPage.razor` shows the built-in tabs first, and then the tabs of the addons.
- `SettingsMenu.razor` shows a menu item for each tab of the addons, right after the three built-in items. The
  item has the caption of the tab as its text, and it has no icon and no hotkey.

## Reasons behind the design

- **The caption is an argument, not a component like `PanelTitle`.** `PanelTitle` works only while its panel is
  rendered. The menu needs the caption while the settings page is closed.
- **The built-in tabs are not registered as addons.** Their menu items have icons, a hotkey, and a text that is
  different from the caption of the tab ("About your Blazing Story"). `AddSettingsTab` supports none of these, so
  the menu would have to find the built-in tabs and skip them. They only share `SettingsTabDescriptor` with the
  tabs of the addons.
- **The menu items of the addons are `Command` objects outside `CommandService`.** So they look the same as the
  other items, but they do not appear on the Keyboard shortcuts page.

## Addons in the service container of the app

`BlazingStoryApp` also initializes every `IAddon` in the service container of the app, not only the addons of the
`OnInitialize` callback. With this, `AddBlazingStoryMcpServer()` adds the "MCP Server" tab, and the user does not
have to change `App.razor`.

The MCP tools render the app to collect the stories, so `IAddon.Initialize` of such an addon also runs on each
call of an MCP tool. Keep it free of slow work and of JavaScript calls. Register the addon as transient, so that
each `BlazingStoryApp` gets its own instance.

## The URL on the "MCP Server" tab

`MapBlazingStoryMcp` puts a `McpEndpointMarker` on its endpoints. The tab finds the endpoint with this marker, and
joins its path to `NavigationManager.BaseUri`. In a Blazor Server circuit, the base URI comes from the browser, so
the URL is right even behind a reverse proxy.

If the app does not call `MapBlazingStoryMcp`, the tab tells the user to call it.

## Known limits

- **The names of the tabs are not checked.** If two tabs have the same name, the first one is shown for both.
- **The URL is wrong when only the MCP server is inside `app.Map("/sub", ...)`.** The endpoint does not know the
  path of that branch. `MapGroup` and `UsePathBase` have no such problem.
