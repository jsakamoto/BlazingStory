# E2E Tests

This document explains how to run the end-to-end tests in `Tests/BlazingStory.E2E.Test`, what each of them
checks, and what to know when you write a new one.

These tests build, run, and publish the fixture apps in `Tests/Fixtures`, and then check them from the outside.
They find problems that the unit tests cannot see, such as a member that the IL trimmer removed from a
published app. The `tests` workflow on GitHub does not run them, so run them on your machine.

## How to run them

```
cd Tests/BlazingStory.E2E.Test
dotnet test
```

A full run takes about 4 minutes on a PC with 24 logical processors, and longer on a smaller one. On the first run,
the first test that uses a browser downloads Chromium for Playwright.

## What they check

### Tests for many SDKs and target frameworks

- `BuildXmlDocCommentTest` checks that `BlazingStory/Build/BlazingStory.targets` puts the XML
  documentation comment files (`.xml`) into the build and publish output. This covers the files of the
  app, of the libraries it refers to, and of the framework. The Docs pages read these files to show
  the descriptions of components. The test runs for both Blazor WebAssembly and Blazor Server apps.
  The `dotnet run` test of Blazor WebAssembly also changes a comment and runs the app again. It checks that the dev
  server sends the new content after this incremental build, even in the compressed response (issue #164).
- `ReferenceWebAppTest` checks that a Blazor WebAssembly app can refer to a project of the Web SDK, such as
  a Blazor Web App (issue #171). It builds such an app with each SDK. It also publishes the
  `BlazingStoryApp4` fixture, only for .NET 11, and checks in a browser that a component of the referenced
  `BlazorWebApp1` fixture renders with its scoped CSS.
- `StoryIndexAPITest` publishes a Blazing Story app as Blazor WebAssembly, which trims the IL. Then
  it checks in a browser that `BlazingStory.getStoryIndex()` returns the story index.
- `StoryTemplatesTest` builds the `StoryTemplatesLib1` fixture. Its `.stories.razor` files are in
  folders with unusual names, and some use `@namespace`. The test checks that the assembly has a
  story template resource for every stories component, and that it does not contain the path of the
  build folder.

### Tests only for .NET 11

All of these open a Blazor WebAssembly app in a browser. `XmlDocCommentDownloadTest` starts the app with
`dotnet run`. The others publish it.

- `XmlDocCommentDownloadTest` checks that the Controls panel shows the summary of a parameter, and that the
  browser downloads only the XML documentation file of the component's assembly. The WebAssembly runtime must
  not download the other XML documentation files while it starts (issue #172).
- `AccessibilityPanelTest` checks that the Accessibility panel shows the axe results. One story renders a
  large table, so its axe result is bigger than 512,000 bytes. It also checks that the results appear when the
  preview frame is put into the page late, and that a Docs page and a preview frame opened in a new tab do not
  load axe.
- `BuiltInLayoutTest` checks that a story shows up with each of the built-in layouts. The trimmer once removed
  their constructors (issue #170).
- `CodeHighlightingTest` checks that the code blocks of a Markdown page and the "Show code" view of a Docs page
  are highlighted. The Markdown page uses languages from both language registries (see
  [syntax-highlighting.md](design/syntax-highlighting.md)).
- `ControlsPanelTest` checks the following things.
  - The date and time editors of the Controls panel send a new value to the story, and clearing a nullable one
    sends null.
  - A parameter with `<ArgType Hidden="true">` has no row on the Controls panel of the canvas page and of a
    Docs page, while its argument still reaches the component.
  - The `DefaultValue` of `<ArgType>` is on the Controls panel and in the preview right after a story is opened, and
    also in a preview frame opened by itself (issue #178). After a reset, the preview does not keep an edited value,
    also when the story has no initial value for it (issue #180).
  - A list of numbers and a list of strings reach the preview after an edit, also when they become empty. A list of
    objects of a custom class always stays as the story gave it (issue #179).
  - The arrow keys, F4, Alt+Down, Alt+Up, Enter, and Escape work on the searchable drop-down list of an enum
    parameter with more than 20 values.
- `RenderFragmentArgumentTest` checks that a `RenderFragment` argument with a component that injects a service,
  such as `NavLink`, shows up in the preview, on the Controls panel, and in "Show code" (issue #177). It also checks
  that an `@onclick` inside a `RenderFragment` argument works in the preview (issue #179).
- `KeyboardShortcutsPanelTest` opens the keyboard shortcuts page of the settings. It checks that Tab and
  Shift+Tab move the focus between the key inputs, and that Tab, Shift+Tab, and Escape are not recorded as
  shortcuts, while another key is.
- `SettingsTabTest` opens a settings tab that an addon adds from the settings menu of the sidebar. The tab component
  injects a service, so this also finds a problem of the IL trimming.
- `BrowserHistoryTest` opens stories one after another, and moves back and forward in the browser history. It
  checks that the manager window and the preview frame always show the same story, also after an argument is
  edited and after a visit to the Docs page. It also opens the URL of a story that does not exist, and checks that the
  preview shows a message, that other stories open after that, and that the settings page closes.

## How the tests share the PC

NUnit runs the test classes at the same time, and most of the time goes to the builds of the fixture apps.
`TestFixtureSpace.CreateAsync` makes a test wait until it can build, and there are two kinds of waiting.

- **Apps that do not refer to the `BlazingStory` project**, such as `EmptyBlazorWasmApp1`. Up to one third of the number of
  logical processors can build at once. With more builds, they compete for the CPU, and the tests that wait for the `Now
  listening on` output of `dotnet run` time out.
- **Apps that refer to it**, such as `BlazingStoryApp1`. Only one can build at a time, because a build of the libraries
  writes files, such as CSS and JavaScript, into their source folders. The lock is the file
  `BlazingStory/obj/library-build.lock`, so that it also works between the E2E tests and the tests of the VRT project
  template.

The turn ends when `PublishBlazorWasmAppAsync` finishes, or when the `TestFixtureSpace` is disposed.

## When you write a new test

- **Get a published app from `SharedPublishedApp.GetAsync`.** It publishes each fixture app only once, and all
  the test classes share it. Publishing takes most of the time of such a test.
- **Put `[Parallelizable]` on the test class, and start the browser with `TestBrowser.LaunchAsync`.** Without the
  attribute, the class runs alone, after all the others. `TestBrowser` installs Chromium only once for all the classes.
- **Use `-p:CompressionEnabled=false` to publish without the compressed files.** `BlazorEnableCompression=false` has no
  effect. Keep the IL trimming on, because it is the default of an app and it has caused problems.
- **Pass `TestFixtureSpace.ConfigureXProcessOptions` to `XProcess.Start` when you start the `dotnet` command.**
  It removes the environment variables that `dotnet test` and the C# Dev Kit of VS Code set for the test
  process. With them, a build with an older SDK uses the wrong SDK or fails with `MSB4062` (issue #156).
- **Adding a stories file to `BlazingStoryApp1` also changes the unit tests.** `StoriesRazorDetectorTest` in
  `Tests/BlazingStory.Test` expects the exact number of its stories files, and `StoryContainerTypesDetectorTest`
  expects their exact list.
- **A Docs page has one preview frame for each story.** So `page.Locator("iframe")` alone can match more than
  one element there, and Playwright then throws.
