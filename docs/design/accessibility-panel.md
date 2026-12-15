# Accessibility Panel

This document explains how the Accessibility panel gets axe results from the preview frame, and why
it works this way. Read it before you change `BlazingStory.Addons.BuiltIns/Panel/Accessibility/`.
Most rules below fix a real bug or a real waste that was found in December 2026. If you remove one,
the old problem comes back.

## Who does what

The manager window (the page with the sidebar and the addon panels) and the preview frame (the
`iframe.html` inside the canvas page) run as two separate Blazor apps. They talk only with
`postMessage`, through the `Window` class of BlazingStory.ToolKit.

- `AccessibilityPanel.razor` runs in the manager window. It shows the results.
- `AccessibilityPanelPreviewDecorator.razor` runs in the preview frame. It runs axe and sends the
  results. axe itself (`axe.min.js` of the npm package, about 650 KB) is loaded only on the first scan.
- `AccessibilityPanelAddon.Message` defines the messages.

| Message | Direction | When |
|---|---|---|
| `AxeResult` | preview frame to manager window | After each scan. The body is the object URL of the result, a space, and the `IStory.NavigationPath` of the scanned story. |
| `RequestAxeResult` | manager window to preview frame | Once, right after the panel subscribes to the messages. |
| `RunAxe` | manager window to preview frame | When the user clicks the rerun button. |

A result is not sent as text. The preview frame puts it in a `Blob` and sends an object URL, because
a large result can break a Blazor Server circuit. The panel reads the URL as a stream (a result can
be bigger than the 512,000 bytes default limit, issue #159) and then revokes the URL.

## The usual flow

```
[manager window] The user opens a story. The canvas page and the Accessibility panel render.
[manager window] The panel subscribes to the messages and sends RequestAxeResult.
                 Window.PostMessageAsync waits for the iframe, checking every 100 ms.
[preview frame]  IFrame.razor learns that the canvas page shows the frame (ViewMode.Story),
                 and renders the story and the preview decorators.
[preview frame]  The Accessibility preview decorator schedules a scan, runs axe, and sends AxeResult.
[manager window] The panel shows the result, because its NavigationPath matches the current story.
[preview frame]  RequestAxeResult arrives. Nothing has rendered since the scan,
                 so the decorator sends the same result again without running axe.
```

## Rules in the preview decorator

1. **It scans only when the cascaded `ViewMode?` is `ViewMode.Story`.** The Docs pages, a frame
   opened in a new tab, and a frame in the iframe pool do not scan. See
   [preview-frame-view-mode.md](preview-frame-view-mode.md).
2. **Every render schedules a scan.** `OnAfterRenderAsync` calls `ScheduleScan`. The first scan waits
   100 ms, and later scans wait 10 ms. A new call cancels the waiting one, so a burst of renders ends
   in one scan. Changes of args, globals, the story, and `ViewMode?` all reach the decorator as renders.
3. **axe cannot run twice at the same time.** If a render comes while a scan runs, the next scan waits
   200 ms after the current one.
4. **A result is dropped if a render came while it was made.** It shows the screen before the
   render, and the next scan is already scheduled by rule 3. The decorator revokes the dropped URL.
   Without this rule, the panel showed the old screen until the next scan finished.
5. **`RequestAxeResult` runs axe only when it has to.**
   - If a scan is waiting or running, it does nothing, because that scan sends its result anyway.
   - If nothing has rendered since the last result was sent, it sends that result again. The
     JavaScript side keeps the last result as a `Blob` and makes a new object URL for it, because the
     panel revoked the old one. The decorator counts its renders to know this (`_RenderCount` and
     `_PostedRenderCount`).
   - Otherwise, it schedules a scan.
6. **`RunAxe` always schedules a new scan.**

## Rules in the panel

- **It shows a result only when the `NavigationPath` matches the current story.** It also keeps the
  latest result for any story, because a result can arrive before the panel knows the new story.
- **It sends `RequestAxeResult` once, right after it subscribes.** A result sent before the
  subscription is lost, so the panel asks for one. It never sends the request again on its own.
- **When the story changes, it keeps the previous result for 100 ms.** If the new result arrives in
  that time, the panel shows it without flashing an empty list. Otherwise the panel clears the list.
  The rerun button clears the list at once.
- **A sequence number decides which result wins.** Reading a large result takes time, so a newer
  result can finish reading first.
- **Errors when sending a message to the preview frame are ignored.** The frame may not be in the
  page yet. It scans by itself once it is rendered.

## Do not do these

- **Do not make the panel poll the preview frame or wait for it with a timeout.** `PreviewFrame` puts
  the iframe into the page only after `IntersectionView` reports it visible, and a hidden page, such as
  a background tab, never reports it. An older version asked "are you ready?" (`AskReady`, `Ready`)
  again and again, then threw after 3 seconds. That stopped the whole WebAssembly app (issue #157).
- **Do not identify a story by its title and name.** Use `IStory.NavigationPath`. It is the same value
  as the story ID in the URL, and the rest of the app already treats it as unique.
- **Do not decide whether the frame is on the canvas page by looking at CSS classes of the manager
  window.** Use the cascaded `ViewMode?`.

## Ideas that were rejected

- **Skipping `RequestAxeResult` on the panel side when it already has the result.** The panel sends
  the request right after it subscribes, before any result can arrive. So the panel can never know.
  The check must be in the preview frame, which knows whether a scan is waiting or running.
- **Waiting for a result before sending the request.** This needs a timeout, which is what issue #157
  was about.
- **Always sending the last result again for `RequestAxeResult`.** The result can be old if the story
  rendered after it. The render count check in rule 5 prevents that.

## Known limits

- **`Window.PostMessageAsync` waits up to 3 seconds for the iframe** (30 checks, 100 ms apart) and then
  throws. In a hidden tab the panel's request ends this way, and the panel ignores the error. This
  was left as it is in December 2026, because `Window` is a public API of BlazingStory.ToolKit and the
  behavior is correct. Note that the 100 ms wait is also why `RequestAxeResult` usually arrives after
  the first scan. If you change it, measure the number of axe runs again.
- **The decorator scans again only when it renders.** If a story component changes its own DOM (for
  example after it loads data), the decorator does not notice. The rerun button covers this.
- **Opening a story still scans once at startup even when nothing changes.** This is expected. The
  extra startup scans came from re-rendering, see [story-rerendering.md](story-rerendering.md).

## How to check a change

- Run `AccessibilityPanelTest` in `Tests/BlazingStory.E2E.Test` (see "Running the E2E Tests" in
  AGENTS.md). It covers a large result, a preview frame that appears late (it delays the
  `IntersectionObserver` callbacks by 7 seconds), a Docs page, and a frame opened in a new tab.
- To count scans in a browser with Playwright, do these things.
  - Count `AxeResult` messages with a `message` listener that `addInitScript` adds to the top window.
  - Count axe runs by wrapping `window.axe.run` inside the preview frame with `frame.evaluate`, after
    axe has been loaded once.
  - Make scans overlap with renders by slowing the CPU 6 times
    (`Emulation.setCPUThrottlingRate` of a CDP session).
- With Playwright MCP, use a new browser context (`browser.newContext()`) after you rebuild the app.
  The default context caches `_framework` files, and the browser then rejects them because their
  integrity hashes changed.
