# Implementation Plan of the stdio MCP Server

This document is the plan for a new way to give AI agents access to a Blazing Story app. The plan was made on
January 2, 2027. Only small experiments were done, and nothing is implemented yet. Update the status table below
when a phase is done.

An MCP (Model Context Protocol) server gives tools to an AI agent. Today, the BlazingStory.McpServer package
adds an MCP server to a Blazing Story app. It runs inside the ASP.NET Core server of the app and talks over HTTP,
so an app on Blazor WebAssembly alone cannot use it. It also has no browser, so it cannot return a screenshot or
check the accessibility of a story.

The new MCP server is a separate .NET tool that solves both problems. It opens the running app in a headless
browser, which is a browser without a window, and asks the app for information through its JavaScript API.

| Phase | Status |
|---|---|
| 0. Check the risky parts with small experiments | Mostly done, see the results in phase 0 |
| 1. Move the data collection code into the BlazingStory package | Not started |
| 2. Extend the JavaScript API | Not started |
| 3. Make the stdio tool with the information tools | Not started |
| 4. Always show the "MCP Server" tab | Not started |
| 5. Let addons register JavaScript APIs | Not started |
| 6. Add screenshots and accessibility checks | Not started |
| 7. Update the documents and the release steps | Not started |

## How it will work

The user adds the tool to an AI agent once, with the URL of the app. The AI agent starts the tool with `dnx`,
a command of the .NET 10 SDK and later that downloads and runs a .NET tool. They talk over stdio, which means the
standard input and output of the process.

```
[AI agent]          Starts the tool with dnx, and asks for the list of the MCP tools.
[stdio tool]        Returns the list. It does not need the app for this.
[AI agent]          Calls an MCP tool, such as getComponents.
[stdio tool]        Starts a headless browser if there is none yet, and opens the URL of the app.
[headless browser]  The app starts, in the same way as in a normal browser.
[stdio tool]        Calls a function of window.BlazingStory in the page.
[headless browser]  The JavaScript API calls the .NET code of the app. On Blazor WebAssembly this code runs
                    in the browser. On Blazor Server it runs on the server.
[stdio tool]        Returns the result to the AI agent.
```

The JavaScript API is `window.BlazingStory`. It exists today, but it only has `getStoryIndex()` and
`readyView()`, and a few internal members.

## Decisions

These points are agreed. Do not change them without asking the owner of this repository.

### The stdio tool

- **It works with both Blazor WebAssembly and Blazor Server apps.**
- **The first version takes only the URL of a running app.** It does not run `dotnet run` by itself.
- **It controls the browser with PuppeteerSharp, and uses the Chrome or Edge on the machine.** The package of
  Microsoft.Playwright is about 242 MB, and nuget.org accepts packages only up to about 250 MB. The package of
  PuppeteerSharp is about 5 MB.
- **An option can replace the browser.** Small headless browsers for AI agents, such as Moli and Obscura, speak the
  same protocol as Chrome (CDP). A small experiment was good for Moli, but not for Obscura (see phase 0).
  Lightpanda is not a candidate, because it does not run natively on Windows and its license is AGPL.

### The BlazingStory.McpServer package

- **It stays, and it is not obsolete.** It is the light way that needs no browser. It keeps its six tools, which
  only return information.
- **New features go only to the stdio tool.** These are the screenshots, the accessibility checks, and the
  functions of addons.
- Think about its future again after people have used the stdio tool for a while.

### The data and the JavaScript API

- **The code that collects the data moves from BlazingStory.McpServer into BlazingStory.** The HTTP server and the
  JavaScript API both call it, so they return the same data.
- **The full-text search of the custom pages does not go into the app.** It would make the download of every
  WebAssembly app larger. The stdio tool gets the pages and searches them by itself.
- **The JavaScript API gets a version number.** The tool and the app can have different versions, so the tool must
  be able to notice an app that is too old.

### The "MCP Server" tab of the settings page

- **The tab moves into the BlazingStory package and is always shown.** Today it appears only with
  BlazingStory.McpServer. An app without that package can use the stdio tool too, and its users must be able to
  find it.
- **BlazingStory.McpServer stops adding a tab.** It registers an internal service that returns the path of the HTTP
  endpoint. The path is null when the app does not call `MapBlazingStoryMcp()`.
- **The tab is released together with the stdio tool.** Before that, it would have nothing to show.

| The app | What the tab shows |
|---|---|
| Does not use BlazingStory.McpServer | The settings for the stdio tool, with the URL of the app and the version of the tool that matches the app |
| Uses it, and calls `MapBlazingStoryMcp()` | The HTTP URL first, and then the settings for the stdio tool in a collapsed section. The heading of this section says that screenshots and accessibility checks need the stdio tool. |
| Uses it, but does not call `MapBlazingStoryMcp()` | The hint to call it, and the settings for the stdio tool |

### The functions of addons

- **An addon registers its JavaScript functions in C#, with a new method of `IAddonBuilder`.** It gives a name, a
  description, an input schema, and a hint that says whether the function only reads. It can also give an output
  schema.
- **Only registered functions are public.** A function that an addon happens to export is not.
- **The JavaScript module of a function is loaded only when the function is called.**
- **The stdio tool turns each registered function into an MCP tool automatically.** The app returns the list
  through the JavaScript API, and the tool passes it on.
- **The stdio tool also carries the definitions of the built-in functions.** An AI agent asks for the list of the
  tools at its start, even when the app is not running. Some AI agents also ignore the message that says that the
  list has changed.

### The accessibility check

- **It does not go through the Accessibility panel.** The tool opens
  `iframe.html?viewMode=story&id=<story ID>` in its own browser tab, waits until the page settles, runs axe there,
  and gets the result as a return value. The wait has an upper limit. So there is no message between two windows,
  and no question about which scan a result belongs to.
- **The first version checks one story for each call.**
- **The result is a summary.** The raw axe result of one story was about 776 KB, which is too much for an AI agent.

## Phases

Each phase ends with a state that builds and passes all the tests. Write the tests first where it is possible.

### Before phase 1

The branch `refactor/compact-code`, which is not on GitHub yet, changes `StoriesTool.cs`, `CustomPagesTool.cs`,
and other files of BlazingStory.McpServer. Wait until it is merged into `main`, and then merge `main` into this
branch. Phase 1 moves the same code, so the other order makes large conflicts.

### Phase 0. Check the risky parts with small experiments

Most of these checks were done on January 2, 2027, on Windows, with PuppeteerSharp 26.3.0 and Chrome and Edge 159.
The code was outside the repository and is not kept. The WebAssembly app was the live demo on GitHub Pages. The
Blazor Server app was made from the project template of version 1.0.0-preview.109.

| Check | Result |
|---|---|
| PuppeteerSharp calls `getStoryIndex()` on the main page of both kinds of apps | It works, with Chrome and with Edge on the live demo. |
| Time until `getStoryIndex()` answers on the live demo | About 2 to 3 seconds for the first load, and about 1 second for a reload. On the small Blazor Server app on the same machine, a reload took about 0.2 seconds. |
| `getStoryIndex()` on the page of one story (`iframe.html`) | **It never answers.** It waits for the navigation tree, and only the sidebar builds that tree. This page has no sidebar. |
| `readyView()` in a hidden tab | **It never answers**, because the CSS transition does not run there. It works when the tab turns on `Emulation.setFocusEmulationEnabled` of CDP, or when the tab has its own browser context. |
| `https://localhost` | It works with the trusted development certificate. With a certificate that is not trusted, the page does not open, unless the `AcceptInsecureCerts` option of PuppeteerSharp is on. |
| Rendering a component to HTML inside WebAssembly, without `IServer` | It works in a small app without IL trimming. The component used `NavigationManager`, `HttpClient`, and an asynchronous `OnInitializedAsync`. |
| Starting `dnx` on Windows | On Windows, `dnx` is a `.cmd` file. Node.js cannot start it directly. `dotnet dnx <package>` does the same, and Node.js can start it. It also works with the .NET 10 SDK. It was not tried with a real AI agent or on other systems. |
| A story ID that does not exist | The page shows an error message, and `readyView()` still answers. So the tool must check by itself that the story is there. |
| The Blazor Server app stops and starts again | While it is stopped, a call does not answer (the test waited 8 seconds). Five seconds after the restart, a call from the same open page worked again. |

One check is left.

- Render a real custom page to HTML in a published WebAssembly app, which trims the IL. Do it at the start of phase 2.
  If it does not work, the tool can open the custom page in a browser tab and read its HTML.

#### Small headless browsers

Moli 1.1.39 and Obscura 0.3.0 were also tried on January 2, 2027, with their official Windows builds. PuppeteerSharp
connected to each of them in the same way as to Chrome. The memory is the sum of all processes with four pages
open, measured once.

| Check | Chrome 159 | Moli | Obscura |
|---|---|---|---|
| `getStoryIndex()` on the WebAssembly app | Works | Works | Works |
| `readyView()` | Works | Works | Never answers |
| Blazor Server app | Works | Works | Does not work. The circuit does not start. |
| Screenshot of one story (a simple button) | Right | Almost the same | The corners of the button are wrong |
| axe on one story | 4 rules passed | The same 4 rules | 3 rules passed, without `color-contrast` |
| Main window with the sidebar and the panels | Right | The story in the preview frame is missing | The story is missing, and the layout of the panel is broken |
| Memory | 1003 MB | 404 MB | 315 MB |

Moli passed every check that this plan needs. Its problem with the main window does not matter, because the tool opens
the page of one story directly. Obscura is not ready yet. Chrome and Edge stay the default, because a
screenshot has to show what the users see. Only simple stories were tried, so compare more of them before the
documentation mentions Moli.

The Chrome screenshot of the Blazor Server app was taken before `readyView()` answered, and it was half covered by the
fading background. So the tool must wait for `readyView()` before it takes a screenshot.

### Phase 1. Move the data collection code into the BlazingStory package

- Move the code in `StoriesTool` and `CustomPagesTool` that builds the results, and the types in `ResultTypes`, into
  an internal class of BlazingStory. BlazingStory already has `InternalsVisibleTo` for BlazingStory.McpServer.
- Keep the part that renders the index page on the server in BlazingStory.McpServer. Only the HTTP server needs it.
  In a browser, the app is already running and the stores already have the stories.
- Keep `Bm25Scorer` out of BlazingStory. The HTTP server and the stdio tool both need it, so share the source file
  between the two projects.
- Keep the results and the descriptions of the six tools as they are.

**How to check.** The tests in `Tests/BlazingStory.McpServer.Test` pass without any change to what they expect.
Compare the size of a published WebAssembly app before and after this phase.

### Phase 2. Extend the JavaScript API

- Add these functions to `BlazingStoryAPI.cs`, `BlazingStoryAPI.ts`, and `js/types/blazing-story-api.d.ts`. The
  names are a proposal.

| Function | Returns |
|---|---|
| `getApiVersion()` | The version number of the JavaScript API |
| `getComponents()` | The same as the MCP tool `getComponents` |
| `getComponentParameters(componentName)` | The same as the MCP tool `getComponentParameters` |
| `getComponentStories(componentName)` | The same as the MCP tool `getComponentStories` |
| `getCustomPages()` | The same as the MCP tool `getCustomPages` |
| `getCustomPageContent(pageTitle)` | The same as the MCP tool `getCustomPageContent` |

- Be careful with the IL trimming. The trimmer can remove the constructors and the properties of the result types,
  and then the promise of the function never settles. `getStoryIndex()` can fail in the same way.
- Read the stories from `StoriesStore` and the custom pages from `CustomPageStore`, not from `NavigationService`. The
  functions then also work on the page of one story, where `getStoryIndex()` never answers (see phase 0).
- Keep `getStoryIndex()` and `readyView()` as they are. The VRT project template uses them.

**How to check.** Extend `StoryIndexAPITest` to all of the functions, on a published WebAssembly app. Add the same
test for a Blazor Server app, because no test checks the JavaScript API there today.

### Phase 3. Make the stdio tool with the information tools

- Add a new project for the tool, with `PackAsTool` and .NET 10 as its target framework. It uses the
  ModelContextProtocol package and PuppeteerSharp. It does not refer to the BlazingStory package. They share only
  the JSON of the JavaScript API, so a tool can work with an app of another version.
- Make the MCP tools with handlers for the list and for the calls, not with fixed attributes. The tools of the
  addons in phase 5 are known only at run time.
- Give it the same six tools, with the same names and results as the HTTP server. Do the search of the custom pages
  inside the tool.
- Start the browser on the first call, and close it when the tool ends, also when the AI agent stops the tool
  suddenly.
- Open each tab with focus emulation turned on. Otherwise a hidden tab never gets ready (see phase 0).
- Give every call to the JavaScript API a time limit, because a call to a stopped Blazor Server app never answers.
- Accept a certificate that is not trusted only when the URL is on localhost. `AcceptInsecureCerts` works for the
  whole browser, so the tool must not open other sites in it.
- Write all logs to the standard error. The standard output is only for MCP messages.
- Return an error that says what to do in each of these cases. The app is not running, the URL is not a Blazing
  Story app, the JavaScript API is too old, or there is no Chrome or Edge.

**How to check.** Write unit tests for the handlers, with a fake app. Write an E2E test that starts the real tool
as a process, connects an MCP client to it, and calls each tool on a WebAssembly app and on a Blazor Server app. The
test can give the Chromium of Playwright to the tool, so that it does not depend on the browsers of the machine.

### Phase 4. Always show the "MCP Server" tab

- Move `McpServerSettingsTab.razor` into BlazingStory, and register it in `ConfigureAddons` of
  `BlazingStoryApp.razor` as a built-in addon. Keep the name `mcpserver` in the URL.
- Add an internal interface to BlazingStory, such as `IMcpHttpEndpoint` with `string? GetPath()`. BlazingStory.McpServer
  implements it with `McpEndpointMarker`. The tab gets it from the service container of the app, and it is null
  without the package.
- Remove `McpServerSettingsAddon` from BlazingStory.McpServer. `IAddon` services in the container of the app stay
  supported, because other packages can use them.
- In the settings, start the tool with `dotnet dnx`, not with `dnx`, which some programs on Windows cannot start.
- Show the settings for the stdio tool as JSON with a copy button. Build it from `NavigationManager.BaseUri` and the
  version of BlazingStory.

**How to check.** Write bUnit tests for the three cases in the table of the decisions. Update
`McpServerSettingsTabTest` and the tests that list the tabs or the menu items of the settings page.

### Phase 5. Let addons register JavaScript APIs

- Add a method to `IAddonBuilder`, such as `AddJavaScriptApi`, with the metadata from the decisions.
- Add `getTools()` and `callTool(name, args)` to the JavaScript API. The first returns the metadata of the registered
  functions. The second loads the module and calls the function.
- Let an addon say where its function runs, which is the main page or the page of one story. The accessibility check
  needs the page of a story.
- In the stdio tool, add the functions of `getTools()` to the list of the MCP tools, and send
  `notifications/tools/list_changed` when the list has changed.
- Decide what happens when two functions have the same name, or when a name is the same as a built-in one.

**How to check.** Add an addon with a function to a fixture app. Check that the function appears as an MCP tool, that
a call returns its result, and that its module is not loaded before the first call. Do this on a published
WebAssembly app too.

### Phase 6. Add screenshots and accessibility checks

- Add an MCP tool that returns a screenshot of a story as an image. The tool takes it by itself, so the app needs no
  change.
- Add an MCP tool that checks the accessibility of a story. Register it from the addon of the Accessibility panel
  with the method of phase 5. Use the axe code in `AccessibilityPanelPreviewDecorator.razor.ts` again. It looks only
  at the DOM, so it does not need the panel.
- Accept argument values for the story, in the same format as the URL of the preview frame.
- Return an error when the story does not exist. The page still gets ready in that case (see phase 0).
- Write one piece of code that waits until the page settles, and use it for both tools. Waiting only for
  `readyView()` is not enough, because a story can load data after that.
- Return only the problems in the accessibility result. For each one, give the rule, the impact, the help URL, and a
  limited number of elements.

**How to check.** Write E2E tests with a story that has a known problem, a story without problems, and a story that
shows its content late. Run `AccessibilityPanelTest` too, because the panel must not change.

### Phase 7. Update the documents and the release steps

- `README.md` says that only Blazor Server can use the MCP server feature. Change that.
- Add the new package to `AGENTS.md` and to [release-procedure.md](../release-procedure.md), which says that there
  are seven packages.
- Update [settings-tabs.md](../design/settings-tabs.md). Write a design note about the stdio tool, move the reasons of
  this document there, and then delete this document.
- Update the documentation site (`mcp-server-feature`), the sample in `Samples/MCPServer`, and the description of the
  MCP option in the Blazor Server project template.
- Write the release notes.

## Releases

Phases 3 and 4 must be in the same release. The proposal is to release phases 1 to 4 first, and phases 5 and 6 later.
In that case, the tab must not mention screenshots and accessibility checks until phase 6 is released.

## Open questions

Ask the owner of this repository before the phase that needs the answer.

| Question | Needed in | Proposal |
|---|---|---|
| What is the name of the package of the stdio tool? | Phase 3 | `BlazingStory.McpServer.Stdio` |
| How does the tool notice that the app was built again? A page that is already open keeps the old code of a WebAssembly app, so the AI agent would get old information. | Phase 3 | Load the page again when the last call was more than a few seconds ago. A reload takes about 1 second on the live demo, so this is acceptable. |
| Does the first release wait for phases 5 and 6? | Phase 4 | No |
| Which functions can an addon register in the first version, only those that read, or also those that change something? | Phase 5 | Both. The hint in the metadata tells them apart. |

## After this plan

The next step is the support of WebMCP, a proposed standard that lets a page give tools to the AI agent of the
browser (issue #181). It will use the same functions and metadata as phase 5. This is why the metadata has an
optional output schema from the start.
