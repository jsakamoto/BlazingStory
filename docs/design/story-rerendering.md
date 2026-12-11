# Re-rendering of Stories

This document explains why a re-render of `BlazingStoryApp` used to reach every story and the
preview decorators, and which code stops it now. Read it before you change `BlazingStoryApp.razor`,
`StoriesRazorDetector.razor`, `Stories.razor`, `Story.razor`, or `CanvasFrame.razor`.

## The chain of re-renders

Both the manager window and the preview frame register stories in the same way.
`StoriesRazorDetector`, inside `BlazingStoryApp`, renders every `.stories.razor` component in a hidden
`<div>`. Each `<Story>` component registers itself when it first renders.

After that, this chain exists on purpose.

```
[both windows]   A Story component re-renders.
[both windows]   Story.ShouldRender calls StoryContext.InvokeShouldRender.
[preview frame]  CanvasFrame receives StoryContext.ShouldRender and re-renders.
[preview frame]  The CascadingValues "Story", "Args", and "Globals" in CanvasFrame notify
                 every preview decorator. (Blazor treats a reference type as "may have changed".)
[preview frame]  Every preview decorator re-renders. The Accessibility decorator schedules a scan.
```

The chain lets a `.stories.razor` component that changes its own state update the preview. So the
chain itself must stay. What must not happen is a re-render that starts from `BlazingStoryApp`.

## The problem found in December 2026

`BlazingStoryApp` re-rendered three times right after startup. Once was when `_InitLevel` changed
after the fonts loaded. The other two came from the `@ontransitionend` handler, because Blazor
re-renders a component after its event handler, both after the synchronous part and after the
returned task completes. Each re-render reached every `Story` component about four times, because
the cascading values were not fixed and the parent also re-rendered.

In a test app with 31 stories, `Story` components re-rendered 372 times in the manager window right
after startup. In the preview frame, `CanvasFrame` re-rendered 12 times, and one of those re-renders
came during the first axe scan, so axe ran twice.

## The guards

Keep all three. Each comment in the code says why in one line.

1. **`BlazingStoryApp` implements `IHandleEvent` without re-rendering.** Its only event handler
   (`@ontransitionend`) changes no state. If you add an event handler that changes state, call
   `StateHasChanged` yourself.
2. **`IsFixed` on the cascading values that never change.** These are the `IServiceProvider` of
   `BlazingStoryApp`, the `StoriesStore` and `StoriesRazorDescriptor` of `StoriesRazorDetector`, and
   the `StoryContainer` and `ComponentParameters` of `Stories`. All of them are set in
   `OnInitialized`. Blazor throws if the value of a fixed `CascadingValue` changes, so do not mark a
   value that can change. The `StoriesStore`, `CustomPageStore`, and `this` cascaded by
   `BlazingStoryApp` to the pages were left as they are, because pages may read properties of
   `BlazingStoryApp` that change with its parameters.
3. **`StoriesRazorDetector.ShouldRender` returns `false`.** Blazor always performs the first render,
   so stories are still registered. A `.stories.razor` component that calls its own `StateHasChanged`
   still re-renders. Hot reload re-renders components even when `ShouldRender` returns `false`
   (`ComponentBase.StateHasChanged` checks `IsRenderingOnMetadataUpdate`, from .NET 8 on). This was
   checked in the ASP.NET Core source, but not with a real `dotnet watch` session.

The re-render after `_InitLevel` changes is still there. It reaches `CanvasFrame` through the cascading
values above that are not fixed. It usually happens before the first axe scan starts, so it does not
cause an extra scan.

## How to check a change

- Add a temporary `Console.WriteLine` to `Story.ShouldRender` and to
  `CanvasFrame.StoryContext_ShouldRender`, and open a story. Right after startup, `Story` should not
  re-render at all.
- Both windows write to the same browser console. To tell them apart, use Playwright's
  `addInitScript` to wrap `console.log` and add `TOP` or `IFR` (`window.parent === window`) in front.
- Remove the temporary lines before you commit.
