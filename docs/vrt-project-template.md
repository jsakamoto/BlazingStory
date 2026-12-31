# VRT Project Template

This document explains how to maintain and test the VRT project template,
`ProjectTemplate/Content/BlazingStoryVRT`. VRT means visual regression testing. The template makes a Node.js
project that opens the stories of a Blazing Story app with Playwright, takes screenshots, and compares them with
the earlier ones (the baselines). The options of the template decide where the baselines are kept, such as the
local disk or a cloud storage.

## Updating the npm packages

Dependabot cannot read the `package.json` of the template because of the `//#if` lines for `dotnet new`.
Instead, the `vrt-template-deps` workflow runs `.github/scripts/CheckVrtTemplateDeps.cs` every week. It opens or
updates an issue that lists the outdated packages, and closes the issue when all of them are up to date. A
package with a caret range is listed only when a new major version is out.

The tag of the Playwright image in `.devcontainer/devcontainer.json` must match the version of
`@playwright/test`, so update both together.

To try the check locally, run this command from the repository root.

```
dotnet .github/scripts/CheckVrtTemplateDeps.cs --dry-run
```

To publish the template with the new packages before the next normal release, see
[release-templates-only.md](release-templates-only.md).

## Testing the template

The tests need Docker. The first run downloads the Playwright image (about 2 GB).

```
cd Tests/BlazingStory.VRTTemplate.Test
dotnet test
```

This is a separate project from the E2E tests, so that a run of the E2E tests does not include it. The `tests`
workflow on GitHub does not run it either.

- One test makes a project from the template with no snapshot storage, and runs its VRT against the
  `BlazingStoryApp3` fixture. The fixture is published and served on the host, and the VRT runs in a container of
  the Playwright image that the project's `devcontainer.json` names. The test checks that the baselines are made,
  that the VRT passes, and that it fails after the CSS of the app changes.
- The cloud storage options are not run, because they need real accounts. Instead, another test makes a project
  for each storage option and runs `tsc --noEmit` on it in the same image.

## Why the VRT project relays localhost

In a container, `localhost` is the container itself. So the VRT project relays a `localhost` URL to
`host.docker.internal` (`scripts/host-relay.ts`). It does not rewrite the URL to `host.docker.internal`,
because the browser treats a plain HTTP page as secure only on `localhost`, and the .NET WebAssembly
runtime does not start on an insecure page.
