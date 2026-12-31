# Stylesheet Build

This document explains how the `.scss` files become `.css` files. Read it before you add a stylesheet or change
`sasscompiler.json`, `sasscompiler.min.json`, or `build/SassCompilerMinified.targets`.

## How it works

`.scss` files are compiled to `.css` and `.min.css` at build time by the `AspNetCore.SassCompiler`
package (Dart Sass, no Node.js, works on Windows, Linux and macOS). It is referenced from BlazingStory,
BlazingStory.ToolKit, and BlazingStory.Addons.BuiltIns, and each project has two config files.
`sasscompiler.json` lists the expanded `.css` outputs and `sasscompiler.min.json` lists the
`.min.css` outputs. The package accepts only one `--style` per run, so `build/SassCompilerMinified.targets`
runs the package's own task a second time for the minified pass.

Compilation is incremental. Dart Sass `--update` skips an output that is newer than its source and
all of the `@import`ed partials. To add a new output, add a `Source` and `Target` entry to both JSON
files of the project.

## The generated files are committed

Commit the generated `.css` and `.min.css` files together with the `.scss` change. Do not edit them by hand.
Dart Sass writes no BOM, always uses LF, and omits the trailing semicolon in minified output.

A build does not change the content of these files when no `.scss` file changed. But on Windows with
`core.autocrlf=true`, the first build in a new clone or worktree replaces the CRLF files with LF files. Then
`git status` can list them as modified, although `git diff` shows no change. Run `git add` on these files to
clear the list. It stages nothing, because the content is the same.

## Ideas that were rejected

- **BuildWebCompiler2022.** It works only on Windows, and needs cmd.exe and Node.js.
- **Excubo.WebCompiler.** It is slower, needs a 200 MB tool download, and has no musl support.

Both were tried in October 2026.

## Known limits

The `@import` rules in the `.scss` files are removed in Dart Sass 3.0, so a major upgrade of the
package needs a move to `@use`.
