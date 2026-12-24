# Errors in Addon Panels

This document explains what happens when an addon panel throws an exception. Read it before you change
`BlazingStory/Internals/Pages/Canvas/AddOnPanel.razor`, `Docs/DocsPage.razor` or the `ErrorBoundary` in `ParameterController.razor`.

## How it works

`AddOnPanel.razor` wraps each panel in an `ErrorBoundary`. When a panel throws while it renders, in a
lifecycle method, or in an event handler, only that panel stops. The rest of the app keeps working.

- The panel shows "This panel stopped because of an error." and a Retry button.
- The tab still shows a title. `ErrorContent` sets it with `PanelTitle` to the name of the panel's
  component type (for example `AccessibilityPanel`), because the panel that normally sets its own
  title is gone.
- When the story changes, `AddOnPanel` calls `Recover()` on every `ErrorBoundary`, so a stopped panel
  gets another chance.

`DocsPage.razor` wraps each panel it renders under the first story in the same way. A stopped panel
shows the message and the Retry button, and gets a new `ErrorBoundary` when you open another page.

Before December 2026, an exception in any panel stopped the whole app. Issue #157 was one such case.

## Known limits

- **`ErrorBoundary` does not catch an exception thrown by `Dispose` or `DisposeAsync`.** Such an
  exception still stops the app. For example, if the JavaScript module of `ActionsPanel` fails to load,
  `ActionsPanel.DisposeAsync` tries to use it again and throws. This was found in December 2026 and is
  not fixed yet. When you write a panel, make its `DisposeAsync` safe even when its initialization
  failed.

## Errors in one row of the Controls panel

`ParameterController` wraps the control of each row of the Controls panel in its own `ErrorBoundary`.
A custom controller of a user (the child content of `<ArgType>`) or the text of a `RenderFragment<T>`
value can throw. Then only that row shows "This control stopped because of an error.", with the
exception message as a tooltip, and the other rows keep working. A stopped row tries again when its
value changes, for example after the reset button. It does not try again on every render, so the same
error is not logged again and again.
