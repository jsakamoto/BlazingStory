# RenderFragment Arguments

This document explains how a story argument of the type `RenderFragment` or `RenderFragment<T>` reaches the
component in the preview. Read it before you change `RenderFragmentKit.cs`, `HtmlParser.cs`, or
`HtmlParserToRenderFragment.cs` in `BlazingStory.ToolKit/Utils`, or before you call `RenderFragmentKit` in a new
place.

The manager window shows the sidebar and the Controls panel. The preview frame is an iframe in it, and it
renders the story. Each of them runs its own copy of the Blazor app, so they cannot share a .NET object. The
manager window sends all the arguments of a story as text in the URL of the preview frame. A
`RenderFragment` is a delegate, so it has to become text, and then a `RenderFragment` again.

## How it works

```
[manager window] PreviewFrame.razor turns each argument into text with
                 RenderFragmentKit.TryToMarkupStringAsync.
                 - A RenderFragment of the story is rendered to HTML with HtmlRenderer of Blazor.
                 - Text that the user typed into the Controls panel is a string, and it stays as it is.
[manager window] The text goes into the "args" query parameter of the URL of the preview frame.
[preview frame]  ControlsPanelPreviewDecorator passes the text to TypeUtility.TryConvertType, which calls
                 ToRenderFragment.
[preview frame]  HtmlParser makes a tree of elements and text nodes, and HtmlParserToRenderFragment makes
                 a RenderFragment from the tree.
```

This happens to every argument on the first view of a story too, not only after an edit. So the preview
always shows a rebuilt `RenderFragment`. It uses the original one of the story only when the URL has no `args`,
for example when someone opens `iframe.html` directly.

Three other places also turn a `RenderFragment` into HTML with `RenderFragmentKit`, to show it as text. They are
the Controls panel, the "Show code" view (`StoriesRazorSource.cs`), and the `getComponentStories` tool of the MCP
server.

## Why there is an HTML parser

`MarkupString` could show the HTML without a parser. But the user can type a component tag, such as
`<SquareButton><SvgIcon Type="Gear" /> Save</SquareButton>`, into the Controls panel. This text reaches the
preview frame as it is, and the browser does not know the component. The parser finds such tags and renders
the real components.

The parser is not a security measure. Do not add code to it for that purpose. Blazor runs a `<script>` element
that comes from a `RenderFragment` with or without the parser.

## Rules for making the HTML

The components in a `RenderFragment` really run while `HtmlRenderer` makes the HTML.

- **Pass the service provider of the app to `RenderFragmentKit`.** A component in the `RenderFragment` can inject a
  service. `NavLink` injects `NavigationManager`, for example. Without the services of the app, `HtmlRenderer`
  throws, and the story does not open (issue #177). The `services` parameter is optional, so the compiler does
  not tell you when you forget it.
- **Use an injected `IServiceProvider`, not the cascaded one.** The cascaded one has only the services of Blazing
  Story. In the MCP server, use the service provider of the scope that the tool makes.
- **In the MCP server, process the stories one by one.** The components of all the stories share the scoped
  services of one tool call, and a service such as `DbContext` cannot be used twice at the same time. An
  older version used `Task.WhenAll`, and the components ran at the same time.

## Rules for the parser

- **Text keeps its character references.** `HtmlRenderer` writes `&` as `&amp;`. The parser keeps the text as it
  was written, and it is rendered with `AddMarkupContent`, so the browser decodes it. `AddContent` would show
  `&amp;` to the user. An attribute value is different. The parser decodes it, because Blazor sets it as a
  plain value.
- **Text is a node, in the same list as the elements.** An older version kept the text of an element apart from
  its child elements, and the text next to an icon was lost (issue #46).
- **Void elements, such as `<br>`, have no closing tag.** Their names are case-sensitive in `HtmlParser`, because
  `<Link>` can be a component.
- **Each `RenderFragment` counts its sequence numbers from 0 in its own local variable.** An older version
  shared the counter with the outer builder, so the numbers changed on every render. Blazor then threw away
  the components in the content and made them again.

## Known limits

These were checked in December 2026.

- **The markup loses its event handlers.** The preview gets only the HTML, so an `@onclick` inside the
  `RenderFragment` of a story does nothing.
- **An exception in the `RenderFragment` stops the page.** When a component in it throws, the preview stays empty,
  and the page shows "An unhandled error has occurred". The fix of issue #177 covers only the missing services,
  and the maintainer decided to leave other exceptions as they are.
- **The components also run in the manager window.** The preview, the Controls panel, and "Show code" each render
  the `RenderFragment` to HTML, with the real services of the app. So a component in it runs several times, and
  "Show code" runs it even while its view is closed.
- **These renders can overlap.** If a component uses a scoped service asynchronously, and the service cannot be
  used twice at the same time, it may throw. This was found by reading the code, and no one has reported it.
- **A transient service with a `Dispose` method stays until the app or the Blazor Server circuit ends.** Each
  render makes a new one. This is the normal behavior of Blazor for every component that injects such a service.
- **`RenderFragment<T>` is rendered with the default value of `T`.** The preview shows this one result for every
  item. If `T` is a class, the context is `null`, and a fragment that reads its members throws.
- **An attribute name with a colon, such as `xlink:href`, is not read.** The start tag then becomes text. The
  preview still shows it as an element when it is alone, but its closing tag is ignored. This is rare, because
  `href` replaced `xlink:href` in SVG.
- **A missing closing tag is not repaired.** In `<p>a<li>b</p>c`, the text `c` ends up inside `<li>`.
- **A component tag works only for known namespaces.** `ComponentExtensions` has the list. An app adds its own
  with `ComponentExtensions.RegisterNamespaces`.

## Ideas that were rejected

- **Leaving the arguments that the user did not edit out of the URL.** The preview would then use the original
  `RenderFragment`. The maintainer decided in December 2026 to keep every argument in the URL.
- **Making a new service scope for each render to HTML.** This would dispose the transient services early. But the
  `NavigationManager` and `IJSRuntime` of Blazor Server belong to the scope of the circuit, and new ones in another
  scope are not connected to the browser.
- **Making the regular expression with `[GeneratedRegex]`.** The generated code makes the assembly larger, and every
  Blazor WebAssembly app downloads it.

## How to check a change

- For the HTML, run `RenderFragmentKitTest` in `BlazingStory.Test`, `StoriesToolTest` in
  `BlazingStory.McpServer.Test`, and `RenderFragmentArgumentTest` in the E2E tests (see
  [e2e-tests.md](../e2e-tests.md)).
- For the parser, run `HtmlParserToRenderFragmentTest` in `BlazingStory.Test`. When you change the regular
  expression in `HtmlParser`, also check a published Blazor WebAssembly app in a browser, because the trimmer can
  remove the components that are found by name.
