# AGENTS.md

## Project Overview

**Blazing Story** is a clone of [Storybook](https://storybook.js.org/) for Blazor, providing a frontend workshop for building and cataloging UI components and pages in isolation. It is built on almost 100% Blazor native, requiring no JavaScript toolchain such as npm or webpack. It also offers an MCP (Model Context Protocol) server feature to expose component information to AI agents.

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
  patches/                     - Local patches applied to vendored third-party assets
BlazingStory.ToolKit/          - Utilities (BlazingStory.ToolKit package)
BlazingStory.McpServer/        - MCP server (BlazingStory.McpServer package)
BlazingStory.Stories/          - Demo/reference Blazor WebAssembly app (no package output)
ProjectTemplate/               - dotnet templates (BlazingStory.ProjectTemplates package)
Samples/                       - Sample applications
Tests/
  BlazingStory.Test/           - Main test project
  BlazingStory.E2E.Test/       - End-to-end tests that build and run fixture apps
  Fixtures/                    - Test fixture projects
build/                         - Custom MSBuild .targets files
docs/                          - Detailed procedures for agents (see "Task Guides" below)
```

## Task Guides

Read the matching document before you start one of these tasks.

| Task | Document |
|---|---|
| Preparing a new release (version number, package references, release notes, NuGet packages) | [docs/release-procedure.md](docs/release-procedure.md) |

## Coding Guidelines

### Keep the code small

Blazing Story apps often run on Blazor WebAssembly. There, every line of library code adds to
the download size of the first page load. Prefer a small change to the existing code over a new
class or a general-purpose helper. For example, the fix for issue #138 is a few lines inside
`XmlDocCommentBase.GetInnerText`, not a new class of over 100 lines.

### IL trimming warnings on reflected types

The libraries set `<IsTrimmable>true</IsTrimmable>`. Some `TypeUtility` methods, such as
`GetTypeDisplayText`, have `[DynamicallyAccessedMembers]` on their `Type` parameter. If you pass
a type that you get by reflection at run time (for example from `Type.BaseType` or
`TypeUtility.GetOpenType`), the analyzer reports IL2072. It is fine to suppress it with
`#pragma warning disable/restore IL2072`. The trimmer cannot track such a type, so the
annotation keeps no extra members and does not make the app bigger. Just make sure the method
does not need those members for the types you pass. For example, `GetTypeDisplayText` only reads
names when you pass a generic type definition.

## Vendored Third-Party Assets

Some third-party assets are committed directly into the repository instead of being
restored by a package manager, because this project intentionally has no JavaScript
toolchain such as npm.

### axe-core

`BlazingStory.Addons.BuiltIns/wwwroot/js/axe.js`, `axe.min.js`, and `axe.d.ts` are a
vendored copy of [axe-core](https://github.com/dequelabs/axe-core) (MPL-2.0), used by
the accessibility panel addon. They are **not pristine**: a local patch is applied on
top of the upstream build, and both JavaScript files carry a "NOTICE: This file has
been modified by the Blazing Story project" comment at the top.

The applied patches live in `BlazingStory.Addons.BuiltIns/patches/`:

| Patch | Purpose |
|---|---|
| `axe-core-resolve-css-import-url.patch` | Makes axe-core resolve relative `@import` URLs against the containing stylesheet instead of the document base URL, which otherwise causes spurious 404s during CSSOM preload |

**When upgrading axe-core**, replace the three files with the new upstream build and
then re-apply every patch in that folder. Each patch file documents its own
re-application procedure in its header, including how to hand-apply the change to
`axe.min.js` (a minified bundle is a single line, so no line-based diff is usable and
the minified identifiers change on every upstream release). After re-applying, run
`node --check` on both JavaScript files and open a story page to confirm the
accessibility panel still works.

Keep the Deque Systems copyright notice at the top of these files. axe-core is
MPL-2.0, the same license as Blazing Story, so the modified files remain under
MPL-2.0 and their source form is published in this repository.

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

## Accessibility Panel

The Accessibility panel runs in the manager window, and axe runs in the preview frame. The preview frame
scans a story by itself when it renders it, and posts the result to the manager window together with the
navigation path of the story (`IStory.NavigationPath`). The panel shows a result only when it belongs to
the current story. Right after the panel subscribes to the messages, it asks for a result once
(`RequestAxeResult`). If a scan is waiting or running, the preview frame does nothing, because that scan
sends its result anyway. If nothing has rendered since the last scan, it sends the last result again
without running axe. This is the usual case, because `Window.PostMessageAsync` waits 100 ms for the
iframe, and a small story is scanned in that time. The rerun button (`RunAxe`) always makes the preview
frame scan again.

Do not make the panel poll the preview frame or wait for it with a timeout. `PreviewFrame` puts the
iframe into the page only after `IntersectionView` reports it visible, and a hidden page, such as a
background tab, never reports it. An older version waited 3 seconds and then threw, which stopped the
whole app (issue #157).

Only the preview frame inside the canvas page scans. The preview decorator checks the cascaded `ViewMode?`
(see "Which Page Shows a Preview Frame") before each scan. This also keeps axe out of a canvas opened in
a new tab and out of visual regression tests.

## Which Page Shows a Preview Frame

The canvas page and the Docs pages show stories in the same kind of preview frame (`iframe.html` with
`viewMode=story`). `PooledIFrame` also moves a loaded iframe between these pages without navigating it.
So the URL cannot tell the code inside the frame which page shows it.

Instead, the container of each page has a `data-bs-view-mode` attribute (`story` on the canvas page,
`docs` on the Docs pages). `IFrame.razor.ts` reads it from `window.frameElement` when the frame starts,
and again when `PooledIFrame` moves the frame (the `bs:poolediframe:attached` and
`bs:poolediframe:released` events). `IFrame.razor` cascades the value as a public `ViewMode?`. It is
`null` when no page of Blazing Story shows the frame, for example in a new tab, in the iframe pool, or
in a page of another origin.

`IFrame.razor` renders the story only after it gets the first value, so that `null` never means "not
known yet". The same value also goes to `<body data-bs-parent-frame>` (`unknown` for `null`), which the
CSS of the layout components uses.

## Running the E2E Tests

`Tests/BlazingStory.E2E.Test` builds, runs, and publishes fixture apps, and then checks them from
the outside. Most of the tests run for many SDK and target framework combinations. It checks the
following things.

- `BuildXmlDocCommentTest` checks that `BlazingStory/Build/BlazingStory.targets` puts the XML
  documentation comment files (`.xml`) into the build and publish output. This covers the files of the
  app, of the libraries it refers to, and of the framework. The Docs pages read these files to show
  the descriptions of components. The test runs for both Blazor WebAssembly and Blazor Server apps.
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

By default, NUnit runs as many tests at once as there are logical processors.
The builds then compete for the CPU, and the `dotnet run` tests fail because they wait only 30 seconds
for the `Now listening on` output. Run this project with four test workers.

```
cd Tests/BlazingStory.E2E.Test
dotnet test --settings .settings/4-test-workers.runsettings
```

A full run takes about 4 to 9 minutes. On the first run, the first test that uses a browser
downloads Chromium for Playwright.
