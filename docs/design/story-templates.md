# Story Templates for the Code View

This document explains where the "Show code" feature gets the source code of a story. Read it before you change
the `_BS_EmbedStoryTemplates` target in `BlazingStory/Build/BlazingStory.targets`, `StoriesRazorSource.cs`, or
`CodeView.razor`.

The "Show code" feature on the Docs pages shows the markup inside `<Template>` of each story. The MCP server
returns the same text as the code snippet of a story.

## How it works

1. At build time, the `_BS_EmbedStoryTemplates` target cuts this markup out of the `.stories.razor` files. It
   embeds one JSON resource for each stories component, which maps story names to their markup. The resource
   name is `BlazingStory.StoryTemplates/` followed by the full name of the component type.
2. At run time, `StoriesRazorSource.GetSourceCodeAsync` reads the markup of the story from the resource.
3. `StoriesRazorSource.UpdateSourceTextWithArgumentAsync` replaces `@attributes="context.Args"` in the markup
   with the current arguments. A `RenderFragment` argument becomes HTML here, so its components run. See
   [render-fragment-arguments.md](render-fragment-arguments.md).

The build cannot see the types that the Razor compiler makes, so the task computes the type name
with the same rule. It uses the `TargetPath` metadata, the root namespace, and the `@namespace`
directives in the file and in the `_Imports.razor` files above it. If a new SDK changes this rule,
the Code view becomes empty, and `StoryTemplatesTest` in the E2E tests fails.

## Rules to keep

Do not put file paths into the assembly for this feature. Older versions did that, and it showed
the folder where the app was built.
