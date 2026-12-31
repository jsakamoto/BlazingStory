# axe-core and npm

This document explains how the build gets [axe-core](https://github.com/dequelabs/axe-core) (MPL-2.0), the
library that the Accessibility panel uses to check a story. Read it before you change `build/AxeCore.targets`
or `js/package.json`, or before you update axe-core. How the panel runs axe is in
[accessibility-panel.md](accessibility-panel.md).

axe-core is the only npm package that the libraries use. `js/package.json` and `js/package-lock.json` set its
version, and its files are not committed. You need Node.js to build this repository, but the users of the NuGet
packages do not.

## How the build uses it

`build/AxeCore.targets` runs `npm ci` in the `js` folder during `dotnet build`, so you do not have to run
npm by hand. It runs only when `js/node_modules` is missing or older than the two JSON files. Then the
target adds `axe.js`, `axe.min.js`, and the `locales` folder to the static web assets of
BlazingStory.Addons.BuiltIns directly from `js/node_modules`. Their URLs start with
`_content/BlazingStory.Addons.BuiltIns/js/`. The browser loads only `axe.min.js`. `axe.js` is there for
debugging, and `locales` is there for future use.

The TypeScript code imports the types of axe-core from `"axe-core"`. The `paths` setting in
`tsconfig.base.json` maps this name to `js/node_modules/axe-core/axe.d.ts`, so an editor finds the types
only after the first build.

## Updating axe-core

Dependabot opens a pull request when a new version of axe-core is out. Before you merge it, run
`AccessibilityPanelTest` in the E2E tests. Do not go below version 4.14.0. Older versions resolve a
relative `@import` URL in a style sheet against the URL of the page, and this causes 404 errors in the
browser console ([axe-core issue #5268](https://github.com/dequelabs/axe-core/issues/5268)).

## Why there is no bundler

No bundler is used, on purpose. The npm package has only one prebuilt script, so tree shaking cannot make it
smaller. With esbuild, the result was about 4% larger than `axe.min.js`.
