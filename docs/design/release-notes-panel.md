# Release Notes Panel

This document explains how the Release Notes panel keeps rich text without putting a Markdown
parser in the Blazor application. Read it before you change `ReleaseNotesPanel.razor`,
`ReleaseNotes.cs`, `build/ReleaseNotesAst.targets`, or the paging styles.

## The source and the output

`RELEASE-NOTES.txt` is the only source that people edit. A release starts with a line such as
`v.1.0.0-preview.104`. A list item starts with `-`.

The MSBuild task `_BS_GenerateReleaseNotesAst` reads this file. It splits one list item into a small
token list and writes JSON files to the `obj` folder. The task is intentionally built into
MSBuild. It must not run in the browser.

The target `_BS_AddReleaseNotesAstToContent` runs this task and adds the JSON files to the `Content` items.
It must run before `ResolveProjectStaticWebAssets`, because that SDK target turns the `Content` items into
static web assets.

The token types are deliberately small.

- `text` keeps normal text.
- `code` keeps text that the source placed between backticks.
- `issue` and `pr` keep a number.
- `user` keeps a validated GitHub login.

The JSON does not contain HTML, complete URLs, CSS, or event handlers. At run time, Razor renders
the closed token set and builds the GitHub URLs from the identifiers.

Normal text and code go through Razor text rendering. Do not replace this with `MarkupString`.
The release note files are fetched web assets, even when the app serves them from the same origin.
Rendering them as trusted HTML would cross a trust boundary.

## Why the build does the parsing

The panel needs richer output than plain lines.

- Backtick text should look like code and use the fixed-width font.
- Issue and pull request numbers should be links.
- Contributor logins should be links with avatar images.

A Markdown parser or a general rich-text renderer would add code to the initial WebAssembly payload.
The release notes are already large, and that parser would stay loaded for the lifetime of the app
even when the user never opens this page.

The build-time task moves the parsing cost out of the browser. `ReleaseNotesPanel.razor` only fetches
one JSON page, deserializes the small model, and renders the known token types. The JSON serializer
uses reflection with trimming annotations. This is smaller than keeping a source-generated JSON
context for this narrow model in the WebAssembly output.

`[DynamicDependency]` on the page load path keeps the public constructors and properties of the
release note models for the JSON deserializer. Keep those annotations if the model changes.

## JSON paging

The task writes 20 versions to one JSON file.

```text
RELEASE-NOTES.0.json
RELEASE-NOTES.1.json
RELEASE-NOTES.2.json
```

Each file has this shape.

```json
{
  "versions": [],
  "totalPageCount": 6,
  "currentPageIndex": 0
}
```

Page 0 contains the newest 20 versions. The panel fetches only the selected page. This limits three
things at the same time.

- The JSON download size.
- The number of managed objects created by deserialization.
- The number of DOM nodes created by the panel.

The source file can keep the complete history. The application does not have to deserialize or
render that complete history at once.

The current page can be in the `page` query parameter. It is one-based for the URL because people
read it, while the JSON file index is zero-based. A missing `page` parameter means page 1. The
buttons, page selector, and `[` and `]` shortcuts all change the page through the same navigation
method.

If a requested JSON file returns 404, `LoadPageAsync` retries page 0. `NavigateToPage` then updates
the URL to the page that it actually loaded. A normal pager move adds browser history. A fallback
or another URL correction replaces the current history entry.

The load sequence number is still needed. If the user requests several pages quickly, or goes back
while a fetch is running, an older fetch can finish last. The sequence number prevents that older
result from replacing the latest page.

## Link rules

Issue and pull request references become links only when the build task can identify them as
references to this repository. A reference with `in OtherRepository` is consumed as text and is not
turned into a local Blazing Story link.

Contributor logins are checked again when the app builds the profile URL. Invalid logins stay as
text. The avatar URL comes from the validated login and is loaded lazily.

External links open in a new tab with `noopener noreferrer`.

## Rules to keep

- Do not add a Markdown, HTML, or sanitizer package to the browser side.
- Do not return trusted HTML from the JSON generator.
- Do not put complete URLs in the JSON. Build them from validated token values in the panel.
- Keep the AST task incremental and write an output file only when its content changes.
- Keep the 20-version chunk size unless a measurement shows that another size is better.
- Keep the panel to one fetched chunk at a time. Do not preload every older chunk.
- Keep page 0 as the fallback when another chunk is missing.
- Keep the page index in the URL so a link opens the same page for another user.

## How to check a change

- Run `ReleaseNotesPanelTest` in `Tests/BlazingStory.Test`.
- Build the Blazing Story app and open the Release Notes page.
- Check a page with inline code, an Issue link, a PR link, and a contributor avatar.
- Open an invalid page URL and confirm that page 1 is shown.
- Use the previous button, the next button, the page selector, `[` and `]`, and browser back.
- Publish a Blazor WebAssembly app with trimming and check that the release note model still
  deserializes.
