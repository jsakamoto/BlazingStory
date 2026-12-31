# Syntax Highlighting

This document explains how Blazing Story colors code blocks. Read it before you change `CompositeLanguageRegistry`,
either of the `CodeBlock` components, or the language registration in `BlazingStoryApp`.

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
