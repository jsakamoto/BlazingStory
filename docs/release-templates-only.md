# Re-releasing Only the Project Templates

This document describes how to publish a new version of only the `BlazingStory.ProjectTemplates` package,
when the other packages have no change. Use it, for example, after you update an npm package of the VRT
project template or the agent skills bundled into the templates.

The steps below use `1.0.0-preview.105` as the current version of the Blazing Story packages. Replace it with
the actual one. The re-released package gets the version `1.0.0-preview.105.1`. If the previous re-release
already used `.1` for the same version, use the next number, such as `.2`.

Do not commit unless the user asks.

Do not put a version tag, such as `v.1.0.0-preview.105.1`, on the Git history for this kind of re-release.
Only a normal release gets a tag.

## 1. Make the change to the project templates

Commit it first, as a normal change. Do not touch `VersionInfo.props`. The other six packages stay at the
current version and are not built or pushed again.

## 2. Add the version line

In `ProjectTemplate/BlazingStory.ProjectTemplates.msbuild`, add a second `<PackageVersion>` line
right after the existing one.

```xml
<PackageVersion>$(Version)</PackageVersion>
<!-- A re-release of only the project templates. Remove this line at the next release. -->
<PackageVersion Condition=" '$(Version)' == '1.0.0-preview.105' ">$(Version).1</PackageVersion>
```

The `Condition` makes the line stop working when `Version` changes, so it cannot leak into the next release.
If a line of the previous re-release is still there, replace it with the new one.
The next normal release removes the line (see [release-procedure.md](release-procedure.md), step 1).

## 3. Write the release notes

Add a block at the top of `RELEASE-NOTES.txt`, above the block of the current version, and follow the rules
of step 4 in [release-procedure.md](release-procedure.md).

```
v.1.0.0-preview.105.1
- Improve: Updated Playwright in the VRT project template to version 1.66.1. (Issue #174)

v.1.0.0-preview.105
...
```

The package embeds the release notes, so finish this step before step 4.

## 4. Pack the project templates

```
dotnet pack ProjectTemplate/BlazingStory.ProjectTemplates.msbuild -c Release
```

This step needs the GitHub CLI (`gh`), because it downloads the agent skills that are bundled into the templates.

## 5. Check the results

- `_dist/BlazingStory.ProjectTemplates.1.0.0-preview.105.1.nupkg` exists. The `.nupkg` files of the other
  packages in `_dist/` are the ones of the previous release, so do not push them again.
- Only `ProjectTemplate/BlazingStory.ProjectTemplates.msbuild` and `RELEASE-NOTES.txt` show up in `git status`,
  besides the change that you made in step 1.

If the user asks for a commit, the subject is
`Version the project templates package as 1.0.0-preview.105.1 for a re-release of only the project templates with <the change>, and add its release notes`.
