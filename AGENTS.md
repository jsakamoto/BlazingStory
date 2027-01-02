# AGENTS.md

## Project Overview

**Blazing Story** is a clone of [Storybook](https://storybook.js.org/) for Blazor, providing a frontend workshop for building and cataloging UI components and pages in isolation. It is built on almost 100% Blazor native, so the apps that use it need no JavaScript toolchain such as npm or webpack. (Building this repository itself needs Node.js. See "Build and Test" below.) It also offers an MCP (Model Context Protocol) server feature to expose component information to AI agents.

License: MPL-2.0

Documentation: https://blazingstory.github.io/docs/

## NuGet Packages

This repository produces the following NuGet packages.

| Package | Role |
|---|---|
| **BlazingStory** | Main library providing Storybook-like UI catalog functionality |
| **BlazingStory.Abstractions** | Foundation layer defining abstract interfaces and base types |
| **BlazingStory.Addons** | Framework for addon extensions |
| **BlazingStory.Addons.BuiltIns** | Built-in addon implementations |
| **BlazingStory.ToolKit** | Shared utility toolkit |
| **BlazingStory.McpServer** | MCP server integration (AI/LLM support) |
| **BlazingStory.ProjectTemplates** | Project templates for `dotnet new` |

## Folder Structure

```
BlazingStory/                  - Main library (BlazingStory package)
BlazingStory.Abstractions/     - Abstract types & interfaces (BlazingStory.Abstractions package)
BlazingStory.Addons/           - Addon framework (BlazingStory.Addons package)
BlazingStory.Addons.BuiltIns/  - Built-in addons (BlazingStory.Addons.BuiltIns package)
BlazingStory.ToolKit/          - Utilities (BlazingStory.ToolKit package)
BlazingStory.McpServer/        - MCP server (BlazingStory.McpServer package)
BlazingStory.Stories/          - Demo/reference Blazor WebAssembly app (no package output)
ProjectTemplate/               - dotnet templates (BlazingStory.ProjectTemplates package)
Samples/                       - Sample applications
Tests/
  BlazingStory.Test/           - Main test project
  BlazingStory.Addons.BuiltIns.Test/ - Unit tests of BlazingStory.Addons.BuiltIns
  BlazingStory.McpServer.Test/ - Unit tests of BlazingStory.McpServer
  BlazingStory.Test.Shared/    - Fixture types shared by the test projects, such as SampleComponent
  BlazingStory.E2E.Test/       - End-to-end tests that build and run fixture apps
  BlazingStory.E2E.Test.Shared/ - Helpers shared by the E2E tests and the VRT template test
  BlazingStory.VRTTemplate.Test/ - Tests of the project that the VRT project template makes
  Fixtures/                    - Test fixture projects
build/                         - Custom MSBuild .targets files
js/                            - Shared TypeScript types, and the npm package list (axe-core only)
docs/                          - Detailed procedures (see "Task Guides" below)
  design/                      - Reasons behind the design (see "Design Notes" below)
```

## Task Guides

Read the matching document before you start one of these tasks.

| Task | Document |
|---|---|
| Preparing a new release (version number, package references, release notes, NuGet packages) | [docs/release-procedure.md](docs/release-procedure.md) |
| Re-releasing only the project templates package with a branch number, such as `1.0.0-preview.105.1` | [docs/release-templates-only.md](docs/release-templates-only.md) |
| Running the E2E tests, or writing a new one | [docs/e2e-tests.md](docs/e2e-tests.md) |
| Updating the npm packages of the VRT project template, or testing it | [docs/vrt-project-template.md](docs/vrt-project-template.md) |

## Build and Test

- You need Node.js. `dotnet build` runs `npm ci` in the `js` folder by itself, so do not run npm by hand.
- Edit the `.scss` files, not the `.css` and `.min.css` files. The build makes those two, and they are committed.
- For the unit tests, run `dotnet test` in the folder of `Tests/BlazingStory.Test`,
  `Tests/BlazingStory.Addons.BuiltIns.Test`, or `Tests/BlazingStory.McpServer.Test`. GitHub runs only these three.
- For the E2E tests, run `dotnet test --settings .settings/4-test-workers.runsettings` in
  `Tests/BlazingStory.E2E.Test`. Without the option, the builds compete for the CPU and some tests time out.
- For the tests of the VRT project template, run `dotnet test` in `Tests/BlazingStory.VRTTemplate.Test`. They need
  Docker.

## Coding Guidelines

### Keep the code small

Blazing Story apps often run on Blazor WebAssembly. There, every line of library code adds to
the download size of the first page load. Prefer a small change to the existing code over a new
class or a general-purpose helper. For example, the fix for issue #138 is a few lines inside
`XmlDocCommentBase.GetInnerText`, not a new class of over 100 lines.

When several components repeat the same markup and logic, a small shared component is better. Use
these before you write the same thing again.

- `NullableEditor` (BlazingStory.Addons.BuiltIns) wraps the editor of a parameter controller of the
  Controls panel. It shows the "Set ..." button while there is no value, and the "null" radio buttons
  for a nullable type. The bool, number, and date and time controllers use it.
- `ToggleToolbarButton` (BlazingStory.Addons.BuiltIns) is an on and off toolbar button. It keeps its
  state in the local storage and passes it to the preview through the global arguments. The Grid,
  Measure, and Outlines addons use it.
- `PopupMenu` and `MenuItem` (BlazingStory.ToolKit) have `CloseOnClick` and `Icon` parameters. Do not
  stop the click event in an item to keep a menu open, and do not write the icon markup of an item by
  hand.
- `CopyButton` (BlazingStory) copies a text to the clipboard, and says "Copied" for a moment. "Show code", the
  code blocks of Markdown pages, and the MCP Server tab use it.
- `AddonToolbarContents`, `ShowSideBarButton`, and `FullScreenButton` (BlazingStory) are the parts of the toolbar
  that the canvas page, the Docs page, and the custom pages have in common. Each page puts them in order by itself.

To handle keys inside one element, do not add a JavaScript file for it. Make a HotKeys2 context for the
element with `HotKeys.CreateContext(ElementReference)`. `Select` (BlazingStory.ToolKit) and
`KeyboardShortcutsPanel` (BlazingStory) do this.

### Do not merge code only because it looks the same

Two pieces of code can look the same by chance. If you merge them, a later change for one of them also changes the
other, or the shared code gets a flag for each caller. Before you merge, ask whether a change on one side always
needs the same change on the other side. The Git history helps. Commits that fixed both in the same way are a good sign.

- If the answer is yes, merge only the part that must stay the same, as a small piece with one role.
- If the answer is no, leave them apart, and make each of them simple in its own place.

For example, `StoriesStore` and `CustomPageStore` have almost the same code, but a story and a custom page are
different things, so they stay apart. The URL of the preview frame and the attributes of a component tag share only
`TypeUtility.TryParseSimpleValue`, because a text such as `(null)` has a special meaning only in the URL.

### IL trimming warnings on reflected types

The libraries set `<IsTrimmable>true</IsTrimmable>`. Some `TypeUtility` methods, such as
`GetTypeDisplayText`, have `[DynamicallyAccessedMembers]` on their `Type` parameter. If you pass
a type that you get by reflection at run time (for example from `Type.BaseType` or
`TypeUtility.GetOpenType`), the analyzer reports IL2072. It is fine to suppress it with
`#pragma warning disable/restore IL2072`. The trimmer cannot track such a type, so the
annotation keeps no extra members and does not make the app bigger. Just make sure the method
does not need those members for the types you pass. For example, `GetTypeDisplayText` only reads
names when you pass a generic type definition.

### IL trimming and injected services

`@inject` in a `.razor` file makes a private property. When a component is created only from a `Type` value, for
example with `DynamicComponent`, the trimmer keeps only the members that `[DynamicallyAccessedMembers]` names. If it
names only public members, the setter of the injected property is removed, and the component fails in a published
app. Use `DynamicallyAccessedMemberTypes.All` there, as `GetParameterControllerType` in `ParameterController.razor`
does. In December 2026, this did not make the published assembly larger.

The unit tests and `dotnet run` do not trim, so they cannot find this problem. Check such a change with an E2E test
that publishes a fixture app.

## Design Notes

Some code looks odd or larger than needed, but each odd part fixes a real bug or a real waste. The
documents below explain the reasons. Read the matching one before you change the code it covers.

| Area | Document |
|---|---|
| The Accessibility panel and how it gets axe results from the preview frame (no polling, issue #157) | [docs/design/accessibility-panel.md](docs/design/accessibility-panel.md) |
| Why the Release Notes page uses build-time JSON AST files and paging | [docs/design/release-notes-panel.md](docs/design/release-notes-panel.md) |
| How the sidebar hides items with filters, such as the tag filter (a `Hidden` flag, not a filtered copy of the tree) | [docs/design/navigation-tree-filters.md](docs/design/navigation-tree-filters.md) |
| How code in a preview frame knows whether the canvas page or a Docs page shows it (the cascaded `ViewMode?`) | [docs/design/preview-frame-view-mode.md](docs/design/preview-frame-view-mode.md) |
| Why `BlazingStoryApp`, `StoriesRazorDetector`, and `Stories` avoid re-rendering (`IHandleEvent`, `IsFixed`, `ShouldRender`), and when the component of a story is created again (the `@key` in `CanvasFrame`, issue #180) | [docs/design/story-rerendering.md](docs/design/story-rerendering.md) |
| What happens when an addon panel or one row of the Controls panel throws (`RetryErrorBoundary` around each panel, `ErrorBoundary` in `ParameterController`) | [docs/design/addon-panel-errors.md](docs/design/addon-panel-errors.md) |
| How an addon adds a tab to the settings page, and how the "MCP Server" tab finds its URL (`AddSettingsTab`, addons in the service container of the app) | [docs/design/settings-tabs.md](docs/design/settings-tabs.md) |
| How a `RenderFragment` argument travels to the preview as HTML text, and why there is an HTML parser (issue #46) | [docs/design/render-fragment-arguments.md](docs/design/render-fragment-arguments.md) |
| How the build gets axe-core from npm, how to update it, and why there is no bundler | [docs/design/axe-core-package.md](docs/design/axe-core-package.md) |
| How the `.scss` files are compiled, and how to add a stylesheet | [docs/design/stylesheet-build.md](docs/design/stylesheet-build.md) |
| Where "Show code" gets the source code of a story (JSON resources made at build time) | [docs/design/story-templates.md](docs/design/story-templates.md) |
| How code blocks are highlighted with Prismizor, and why there are two language registries | [docs/design/syntax-highlighting.md](docs/design/syntax-highlighting.md) |
| Why the libraries refer to the ASP.NET Core packages as `8.0.0`, `9.0.0`, `10.0.0`, and `11.0.0` (on purpose, so do not raise them), and why a security warning of any package, also an indirect one, is left to the app | [docs/design/aspnetcore-package-versions.md](docs/design/aspnetcore-package-versions.md) |
| Why `:` and `;` are not escaped in the URL of the preview frame, and why `UriParameterKit.GetUri` uses the obsolete `Uri.EscapeUriString` | [docs/design/preview-url-format.md](docs/design/preview-url-format.md) |
