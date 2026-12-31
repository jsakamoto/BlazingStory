# AGENTS.md

## Project Overview

**Blazing Story** is a clone of [Storybook](https://storybook.js.org/) for Blazor, providing a frontend workshop for building and cataloging UI components and pages in isolation. It is built on almost 100% Blazor native, so the apps that use it need no JavaScript toolchain such as npm or webpack. (Building this repository itself needs Node.js. See "axe-core and npm" below.) It also offers an MCP (Model Context Protocol) server feature to expose component information to AI agents.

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
js/                            - Shared TypeScript types, and the npm package list (see "axe-core and npm" below)
docs/                          - Detailed procedures for agents (see "Task Guides" below)
  design/                      - Reasons behind the design (see "Design Notes" below)
```

## Task Guides

Read the matching document before you start one of these tasks.

| Task | Document |
|---|---|
| Preparing a new release (version number, package references, release notes, NuGet packages) | [docs/release-procedure.md](docs/release-procedure.md) |
| Re-releasing only the project templates package with a branch number, such as `1.0.0-preview.105.1` | [docs/release-templates-only.md](docs/release-templates-only.md) |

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

To handle keys inside one element, do not add a JavaScript file for it. Make a HotKeys2 context for the
element with `HotKeys.CreateContext(ElementReference)`. `Select` (BlazingStory.ToolKit) and
`KeyboardShortcutsPanel` (BlazingStory) do this.

### IL trimming warnings on reflected types

The libraries set `<IsTrimmable>true</IsTrimmable>`. Some `TypeUtility` methods, such as
`GetTypeDisplayText`, have `[DynamicallyAccessedMembers]` on their `Type` parameter. If you pass
a type that you get by reflection at run time (for example from `Type.BaseType` or
`TypeUtility.GetOpenType`), the analyzer reports IL2072. It is fine to suppress it with
`#pragma warning disable/restore IL2072`. The trimmer cannot track such a type, so the
annotation keeps no extra members and does not make the app bigger. Just make sure the method
does not need those members for the types you pass. For example, `GetTypeDisplayText` only reads
names when you pass a generic type definition.

## axe-core and npm

The Accessibility panel uses [axe-core](https://github.com/dequelabs/axe-core) (MPL-2.0). It is the only
npm package that the libraries use. `js/package.json` and `js/package-lock.json` set its version, and
its files are not committed. You need Node.js to build this repository, but the users of the NuGet
packages do not.

`build/AxeCore.targets` runs `npm ci` in the `js` folder during `dotnet build`, so you do not have to run
npm by hand. It runs only when `js/node_modules` is missing or older than the two JSON files. Then the
target adds `axe.js`, `axe.min.js`, and the `locales` folder to the static web assets of
BlazingStory.Addons.BuiltIns directly from `js/node_modules`. Their URLs start with
`_content/BlazingStory.Addons.BuiltIns/js/`. The browser loads only `axe.min.js`. `axe.js` is there for
debugging, and `locales` is there for future use.

The TypeScript code imports the types of axe-core from `"axe-core"`. The `paths` setting in
`tsconfig.base.json` maps this name to `js/node_modules/axe-core/axe.d.ts`, so an editor finds the types
only after the first build.

Dependabot opens a pull request when a new version of axe-core is out. Before you merge it, run
`AccessibilityPanelTest` in the E2E tests. Do not go below version 4.14.0. Older versions resolve a
relative `@import` URL in a style sheet against the URL of the page, and this causes 404 errors in the
browser console ([axe-core issue #5268](https://github.com/dequelabs/axe-core/issues/5268)).

No bundler is used, on purpose. The npm package has only one prebuilt script, so tree shaking cannot make it
smaller. With esbuild, the result was about 4% larger than `axe.min.js`.

## Stylesheet Build

`.scss` files are compiled to `.css` and `.min.css` at build time by the `AspNetCore.SassCompiler`
package (Dart Sass, no Node.js, works on Windows, Linux and macOS). It is referenced from BlazingStory,
BlazingStory.ToolKit, and BlazingStory.Addons.BuiltIns, and each project has two config files.
`sasscompiler.json` lists the expanded `.css` outputs and `sasscompiler.min.json` lists the
`.min.css` outputs. The package accepts only one `--style` per run, so `build/SassCompilerMinified.targets`
runs the package's own task a second time for the minified pass.

The generated `.css` and `.min.css` files are committed, so commit them together with the `.scss`
change. Do not edit them by hand. Dart Sass writes no BOM, always uses LF, and omits the trailing
semicolon in minified output. An unmodified tree stays clean after a build.

Compilation is incremental. Dart Sass `--update` skips an output that is newer than its source and
all of the `@import`ed partials. To add a new output, add a `Source` and `Target` entry to both JSON
files of the project.

BuildWebCompiler2022 (Windows only, needs cmd.exe and Node) and Excubo.WebCompiler (slower, needs a 200 MB
tool download, no musl support) were tried and rejected in October 2026 in favor of this package.
The `@import` rules in the `.scss` files are removed in Dart Sass 3.0, so a major upgrade of the
package needs a move to `@use`.

## Story Templates for the Code View

The "Show code" feature on the Docs pages shows the markup inside `<Template>` of each story. The
`_BS_EmbedStoryTemplates` target in `BlazingStory/Build/BlazingStory.targets` cuts this markup out
of the `.stories.razor` files at build time. It embeds one JSON resource for each stories component,
which maps story names to their markup. The resource name is `BlazingStory.StoryTemplates/` followed
by the full name of the component type, and `StoriesRazorSource.GetSourceCodeAsync` reads it at run time.

The build cannot see the types that the Razor compiler makes, so the task computes the type name
with the same rule. It uses the `TargetPath` metadata, the root namespace, and the `@namespace`
directives in the file and in the `_Imports.razor` files above it. If a new SDK changes this rule,
the Code view becomes empty, and `StoryTemplatesTest` in the E2E tests fails.

Do not put file paths into the assembly for this feature. Older versions did that, and it showed
the folder where the app was built.

## Syntax Highlighting

Blazing Story highlights code with [Prismizor](https://github.com/jsakamoto/Toolbelt.Blazor.Prismizor),
a C# port of Prism.js. It runs while a component renders, so no JavaScript is involved. It makes the
same token classes as Prism.js, and the `.scss` files of Blazing Story color them. No theme CSS of
Prismizor is linked.

There are two language registries (`IPrismizorLanguageRegistry`).

- The app registers one in its `Program.cs` with `AddPrismizorLanguageRegistry`. It is optional. The
  project templates call it with no languages, and a comment there shows how to add one.
- `BlazingStoryApp.ConfigureServices` registers one in the service provider that `BlazingStoryApp`
  builds and cascades. It has HTML, CSS, JavaScript, Razor, and C#. It is registered before the
  `OnInitialize` callback on purpose, so that an app can replace it like any other internal service.

`CompositeLanguageRegistry` in BlazingStory.ToolKit looks up a language name in the registry of the
app first, and then in the registry of Blazing Story. If neither has it, the code stays plain. Both the
ToolKit `CodeBlock` (the "Show code" view and the Accessibility panel) and `MarkdownPageBase.CodeBlock`
(the code blocks of Markdown pages) use it.

`BlazingStory.targets` sets the `MD2RazorCodeBlockComponent` MSBuild property of MD2RazorGenerator to
`MarkdownPageBase.CodeBlock` only when the app has not set it. This file is imported after the project
file, so this condition is what lets an app use its own component. `MarkdownPageBase.CodeBlock` is a
nested class written in C#, because a `.razor` file cannot declare a nested type. `MarkdownPageBase`
itself is empty, but keep it, because the project files of apps refer to it with
`MD2RazorDefaultBaseClass`.

The Razor grammar is large. On Blazor WebAssembly, the first Razor highlighting takes about 0.1 seconds
more than HTML, because it builds many regular expressions.

## Design Notes

Some code looks odd or larger than needed, but each odd part fixes a real bug or a real waste. The
documents below explain the reasons. Read the matching one before you change the code it covers.

| Area | Document |
|---|---|
| The Accessibility panel and how it gets axe results from the preview frame (no polling, issue #157) | [docs/design/accessibility-panel.md](docs/design/accessibility-panel.md) |
| Why the Release Notes page uses build-time JSON AST files and paging | [docs/design/release-notes-panel.md](docs/design/release-notes-panel.md) |
| How the sidebar hides items with filters, such as the tag filter (a `Hidden` flag, not a filtered copy of the tree) | [docs/design/navigation-tree-filters.md](docs/design/navigation-tree-filters.md) |
| How code in a preview frame knows whether the canvas page or a Docs page shows it (the cascaded `ViewMode?`) | [docs/design/preview-frame-view-mode.md](docs/design/preview-frame-view-mode.md) |
| Why `BlazingStoryApp`, `StoriesRazorDetector`, and `Stories` avoid re-rendering (`IHandleEvent`, `IsFixed`, `ShouldRender`) | [docs/design/story-rerendering.md](docs/design/story-rerendering.md) |
| What happens when an addon panel or one row of the Controls panel throws (`ErrorBoundary` in `AddOnPanel` and `ParameterController`) | [docs/design/addon-panel-errors.md](docs/design/addon-panel-errors.md) |
| How a `RenderFragment` argument travels to the preview as HTML text, and why there is an HTML parser (issue #46) | [docs/design/render-fragment-arguments.md](docs/design/render-fragment-arguments.md) |
| How the searchable drop-down list of `Select` handles the keyboard (a HotKeys2 context, no JavaScript file) | [docs/design/searchable-select.md](docs/design/searchable-select.md) |

## Running the E2E Tests

`Tests/BlazingStory.E2E.Test` builds, runs, and publishes fixture apps, and then checks them from
the outside. Most of the tests run for many SDK and target framework combinations. It checks the
following things.

- `BuildXmlDocCommentTest` checks that `BlazingStory/Build/BlazingStory.targets` puts the XML
  documentation comment files (`.xml`) into the build and publish output. This covers the files of the
  app, of the libraries it refers to, and of the framework. The Docs pages read these files to show
  the descriptions of components. The test runs for both Blazor WebAssembly and Blazor Server apps.
  It also checks that the dev server sends the new content of an XML documentation file after an
  incremental build, even in the compressed response (issue #164).
- `XmlDocCommentDownloadTest` runs the `BlazingStoryApp1` fixture with `dotnet run`, and opens a story in a
  browser. It checks that the Controls panel shows the summary of a parameter, and that the browser
  downloads only the XML documentation file of the component's assembly. The WebAssembly runtime must not
  download the other XML documentation files while it starts (issue #172). This test runs only for
  .NET 11 with the .NET 11 SDK.
- `ReferenceWebAppTest` checks that a Blazor WebAssembly app can refer to a project of the Web SDK, such as
  a Blazor Web App (issue #171). It builds such an app with each SDK. It also publishes the
  `BlazingStoryApp4` fixture, and checks in a browser that a component of the referenced `BlazorWebApp1`
  fixture renders with its scoped CSS.
- `StoryIndexAPITest` publishes a Blazing Story app as Blazor WebAssembly, which trims the IL. Then
  it checks in a browser that `BlazingStory.getStoryIndex()` returns the story index.
- `AccessibilityPanelTest` opens stories of a published Blazor WebAssembly app in a browser, and
  checks that the Accessibility panel shows the axe results. One story renders a large table, so
  its axe result is bigger than 512,000 bytes. It also checks that the results appear when the preview
  frame is put into the page late, and that a Docs page and a preview frame opened in a new tab do not
  load axe. This test runs only for
  .NET 11 with the .NET 11 SDK.
- `StoryTemplatesTest` builds the `StoryTemplatesLib1` fixture. Its `.stories.razor` files are in
  folders with unusual names, and some use `@namespace`. The test checks that the assembly has a
  story template resource for every stories component, and that it does not contain the path of the
  build folder.
- `CodeHighlightingTest` publishes the `BlazingStoryApp1` fixture as Blazor WebAssembly. Then it checks
  in a browser that the code blocks of a Markdown page and the "Show code" view of a Docs page are
  highlighted. The Markdown page uses languages from both language registries.
- `ControlsPanelTest` publishes the `BlazingStoryApp1` fixture as Blazor WebAssembly. Then it checks in
  a browser that the date and time editors of the Controls panel send a new value to the story, and
  that clearing a nullable one sends null. It also checks that a parameter with
  `<ArgType Hidden="true">` has no row on the Controls panel of the canvas page and of a Docs page,
  while its argument still reaches the component. It also checks that the arrow keys, F4, Alt+Down,
  Alt+Up, Enter, and Escape work on the searchable drop-down list of an enum parameter with more than
  20 values. This test runs only for .NET 11 with the .NET 11 SDK.
- `RenderFragmentArgumentTest` opens a story of the published `BlazingStoryApp1` fixture that has `NavLink` in a
  `RenderFragment` argument. `NavLink` injects a service. It checks that the preview, the Controls panel, and
  "Show code" show its markup (issue #177). This test runs only for .NET 11 with the .NET 11 SDK.
- `KeyboardShortcutsPanelTest` opens the keyboard shortcuts page of the settings in the published
  `BlazingStoryApp1` fixture. It checks that Tab and Shift+Tab move the focus between the key inputs,
  and that Tab, Shift+Tab, and Escape are not recorded as shortcuts, while another key is. This test
  runs only for .NET 11 with the .NET 11 SDK.
- `BrowserHistoryTest` opens stories of the published `BlazingStoryApp1` fixture one after another, and moves
  back and forward in the browser history. It checks that the manager window and the preview frame always
  show the same story, also after an argument is edited and after a visit to the Docs page. This test runs
  only for .NET 11 with the .NET 11 SDK.

When a test starts the `dotnet` command, pass `TestFixtureSpace.ConfigureXProcessOptions` to `XProcess.Start`.
It removes the environment variables that `dotnet test` and the C# Dev Kit of VS Code set for the test process.
With them, a build with an older SDK uses the wrong SDK or fails with `MSB4062` (issue #156).

By default, NUnit runs as many tests at once as there are logical processors.
The builds then compete for the CPU, and the `dotnet run` tests fail because they wait only 30 seconds
for the `Now listening on` output. Run this project with four test workers.

```
cd Tests/BlazingStory.E2E.Test
dotnet test --settings .settings/4-test-workers.runsettings
```

A full run takes about 4 to 9 minutes. On the first run, the first test that uses a browser
downloads Chromium for Playwright.

## npm Packages of the VRT Project Template

`ProjectTemplate/Content/BlazingStoryVRT` makes a Node.js project, and Dependabot cannot read its
`package.json` because of the `//#if` lines for `dotnet new`. Instead, the `vrt-template-deps` workflow
runs `.github/scripts/CheckVrtTemplateDeps.cs` every week. It opens or updates an issue that lists the
outdated packages, and closes the issue when all of them are up to date. A package with a caret range is
listed only when a new major version is out. The tag of the Playwright image in `.devcontainer/devcontainer.json`
must match the version of `@playwright/test`, so update both together.

To try it locally, run `dotnet .github/scripts/CheckVrtTemplateDeps.cs --dry-run` from the repository root.

## Testing the VRT Project Template

`Tests/BlazingStory.VRTTemplate.Test` makes a project from the VRT project template with no snapshot
storage, and runs its VRT against the `BlazingStoryApp3` fixture. The fixture is published and served on
the host, and the VRT runs in a container of the Playwright image that the project's `devcontainer.json`
names. The test checks that the baselines are made, that the VRT passes, and that it fails after the
CSS of the app changes. The cloud storage options are not run, because they need real accounts. Instead,
another test makes a project for each storage option and runs `tsc --noEmit` on it in the same image.
It is a separate project, so that a run of the E2E tests does not include it.

It needs Docker. The first run downloads the Playwright image (about 2 GB).

```
cd Tests/BlazingStory.VRTTemplate.Test
dotnet test
```

In a container, `localhost` is the container itself. So the VRT project relays a `localhost` URL to
`host.docker.internal` (`scripts/host-relay.ts`). It does not rewrite the URL to `host.docker.internal`,
because the browser treats a plain HTTP page as secure only on `localhost`, and the .NET WebAssembly
runtime does not start on an insecure page.
