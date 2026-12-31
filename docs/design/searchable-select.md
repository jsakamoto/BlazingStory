# Keyboard Operation of the Searchable Select

This document explains how the `Select` component of BlazingStory.ToolKit handles the keyboard. Read it
before you change `BlazingStory.ToolKit/Inputs/Select.razor`.

`Select` renders a normal `<select>` element for up to 20 items. With more items, it renders a text input
and its own drop-down list, so that the user can filter the items by typing. The Controls panel shows it
for an enum parameter with many values, for example. The browser gives no keyboard operation to this
second form, so the component has to do it. The rest of this document is about this form only.

## Keys

The active option is the highlighted option in the open list. It is not the current value until the user
selects it.

| Key | Action |
|---|---|
| Down, Up | Moves the active option. Opens the list when it is closed. |
| Enter | Selects the active option. |
| Escape, Alt+Up | Closes the list without a change of the value. |
| Alt+Down | Opens the list. |
| F4 | Opens the list, or closes it when it is open. |

## How it works

- `OnAfterRenderAsync` makes a HotKeys2 context for the input element with
  `HotKeys.CreateContext(ElementReference)`. The keys work only while the focus is in this element.
  HotKeys2 also prevents the default action of the keys, so the arrow keys do not move the caret.
- A HotKeys2 callback is not a Blazor event handler, so each callback calls `StateHasChanged` by itself.
- The focus always stays in the input element. `aria-activedescendant` tells a screen reader which
  option is active, and `aria-selected` is `true` on this active option, not on the option of the
  current value. The CSS class `selected` marks the option of the current value.

## Ideas that were rejected

- **A JavaScript file for the component.** PR #148 added `Select.razor.ts` to prevent the default action
  of the keys and to scroll the list. Blazing Story already refers to HotKeys2, and version 6.3.0 or later can
  watch a single element. So the component needs no JavaScript file of its own, and the download of a
  Blazor WebAssembly app stays small.
- **Moving from the last option to the first one, and back.** PR #148 did this too. The active option stops
  at both ends instead, in the same way as a normal `<select>` element on Windows.

F4 and Alt+Up as keys to close the list came from PR #148. The PR was closed without merging, because
the component already had its own keyboard support by then.

`SearchableSelect_KeyboardNavigation_Test` of `ControlsPanelTest` in the E2E tests covers all of these keys.
