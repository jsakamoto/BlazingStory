# Errors in Addon Panels

This document explains what happens when an addon panel throws an exception. Read it before you change
`RetryErrorBoundary.razor`, `AddOnPanel.razor`, `DocsPage.razor`, or `SettingsPage.razor` in
`BlazingStory/Internals`, or the `ErrorBoundary` in `ParameterController.razor`.

## How it works

`RetryErrorBoundary.razor` wraps `ErrorBoundary` of Blazor. After its content throws, it shows the
`ErrorContent` that the caller gives, and a Retry button next to it. It also tries again by itself when
the value of its `RecoverKey` parameter changes, so a caller does not need a reference to it.

`AddOnPanel.razor` (on the canvas page) and `DocsPage.razor` wrap each panel in a `RetryErrorBoundary`.
When a panel throws while it renders, in a lifecycle method, or in an event handler, only that panel
stops. The rest of the app keeps working.

- The panel shows "This panel stopped because of an error." and a Retry button.
- On the canvas page, the tab still shows a title. `ErrorContent` sets it with `PanelTitle` to the name of
  the panel's component type (for example `AccessibilityPanel`), because the panel that normally sets its
  own title is gone. The Docs page has no tabs, so it does not need this.
- When the story changes on the canvas page, a stopped panel gets another chance, because `AddOnPanel`
  passes the story as `RecoverKey`. `DocsPage` does not need `RecoverKey`. The element around its panels
  has the path of the first story as `@key`, so another Docs page gets new panels.

`SettingsPage.razor` wraps the content of the active settings tab in the same way, because an addon can add a
settings tab too. It passes the route as `RecoverKey`, so a stopped tab gets another chance when the user opens
it again.

Before December 2026, an exception in any panel stopped the whole app. Issue #157 was one such case.

## Known limits

- **`ErrorBoundary` does not catch an exception thrown by `Dispose` or `DisposeAsync`.** Such an
  exception still stops the app. For example, if the JavaScript module of `ActionsPanel` fails to load,
  `ActionsPanel.DisposeAsync` awaits the failed task and throws. This was found in December 2026 and is
  not fixed yet. When you write a panel, make its `DisposeAsync` safe even when its initialization
  failed.

## Errors in one row of the Controls panel

`ParameterController` wraps the control of each row of the Controls panel in its own `ErrorBoundary`.
A custom controller of a user (the child content of `<ArgType>`) or the text of a `RenderFragment<T>`
value can throw. Then only that row shows "This control stopped because of an error.", with the
exception message as a tooltip, and the other rows keep working. A stopped row tries again when its
value changes, for example after the reset button. It does not try again on every render, so the same
error is not logged again and again.
