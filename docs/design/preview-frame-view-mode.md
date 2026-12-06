# Which Page Shows a Preview Frame

This document explains how code inside a preview frame learns which page of the manager window shows
it. Read it before you change `IFrame.razor`, `IFrame.razor.ts`, `PooledIFrame`, or the
`data-bs-view-mode` attributes.

## Why the frame cannot tell by itself

The canvas page and the Docs pages show stories in the same kind of preview frame (`iframe.html` with
`viewMode=story`). `PooledIFrame` also keeps loaded iframes in a pool and moves one between these
pages without navigating it. So the URL of the frame says nothing about the page that shows it.

## How it works

```
[manager window] CanvasPage.razor has data-bs-view-mode="story" on its container,
                 and DocsPage.razor has data-bs-view-mode="docs".
[manager window] PooledIFrame puts an iframe into a page and dispatches bs:poolediframe:attached
                 into the iframe's document. When it moves an iframe back to the pool,
                 it dispatches bs:poolediframe:released.
[preview frame]  IFrame.razor.ts reads the nearest data-bs-view-mode above window.frameElement,
                 when the frame starts and on each of those two events.
[preview frame]  IFrame.razor receives the value and cascades it as ViewMode? (a public API).
                 A change re-renders every component that receives it.
```

- The value is `null` when no page of Blazing Story shows the frame. This covers a frame opened in a
  new tab (for example by visual regression tests), a frame in the iframe pool, and a frame in a page
  of another origin (the browser returns `null` for `window.frameElement` there).
- `IFrame.razor` renders the story only after it gets the first value. So `null` never means "not
  known yet". This delays the first render of the story by one JavaScript call.
  `initializeCanvasFrame` still runs after the story has rendered, as before, because other code
  waits for `BlazingStory.canvasFrameInitialized`.
- The same value is also written to `<body data-bs-parent-frame>` (`story`, `docs`, or `unknown`
  for `null`). The CSS of the layout components and of apps uses this attribute, so keep its values.

## Ideas that were rejected

- **Looking for CSS classes such as `.canvas-container` or `.docs-page` above the iframe.** This is
  how it worked before. A class name is a layout detail of another component, and renaming it
  silently breaks the check. The `data-bs-view-mode` attribute exists only for this purpose.
- **Putting the page into the iframe URL.** `PooledIFrame` navigates the iframe when the URL differs.
  A different URL for the Docs pages and the canvas page would make every move a navigation, and the
  pool would lose its point.
- **Sending the value from the manager window with `postMessage`.** A message sent before Blazor in
  the frame has started is lost, so this needs a handshake. The frame is always on the same origin as
  the manager window, so it can simply read the attribute.

## Who uses it

- The Accessibility panel's preview decorator scans only when the value is `ViewMode.Story`. When a
  pooled frame moves from a Docs page to the canvas page, the value changes, the decorator renders,
  and it scans by itself.
- `ViewMode?` is a public API, so third-party addons and stories can use it too. The addon docs of the
  documentation site need an update when a package with this change is released
  (BlazingStory/docs issue #8).
