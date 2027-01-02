# Versions of the ASP.NET Core packages

The libraries in this repository refer to the ASP.NET Core packages of Microsoft by the first version of each
major version, such as `8.0.0`, `9.0.0`, `10.0.0`, and `11.0.0`. This is on purpose. Do not raise these versions,
even when newer patch versions exist or a tool tells you to. Read this document before you change a
`PackageReference` in a library project, or when a review points out that these versions are old.

## Which packages this is about

Each library has one `ItemGroup` for each target framework, with these packages.

- `Microsoft.AspNetCore.Components` or `Microsoft.AspNetCore.Components.Web`
- `Microsoft.Extensions.FileProviders.Abstractions` (only in `BlazingStory`)

When the libraries support a new major version of .NET, add its `x.0.0` version in the same way.

Packages that are not a part of .NET, such as `Toolbelt.Blazor.HotKeys2` and `ModelContextProtocol.AspNetCore`, do not
have to stay at `x.0.0`. The section about security warnings below still applies to them.

## Why they stay at x.0.0

The version in a library is the lowest version that an app can use, not the version that the app will use. An app
that uses `BlazingStory` can refer to `10.0.16` of these packages by itself, and then the whole app uses `10.0.16`.

It does not work in the other direction. If `BlazingStory` required `10.0.16`, an app that must stay on `10.0.10` for
its own reasons could not do so. NuGet reports the downgrade as the error `NU1605`. The developer of the app would then
have to give up either that version or the new version of Blazing Story.

These packages are the core of the app. So the developer of the app decides when to raise them, not this library.

## Security warnings

When you build this repository, NuGet can show the warning `NU1903`, because a package has a known vulnerability. Do not
raise a version in the libraries for this reason. This is the same for every package, also for one that comes only
through another package. For example, `System.Text.Json` comes into `BlazingStory.McpServer` through
`ModelContextProtocol.AspNetCore`.

The developer of the app is responsible for these warnings. The app can raise any of these packages by itself. For a
package that comes through another one, it adds its own `PackageReference` with the fixed version. The libraries only
ask for a low version, so that the app is free to choose.

## Projects that use the latest versions

The project templates, the samples, and the test fixtures have apps, so they refer to later patch versions. The
[release procedure](../release-procedure.md) says when to update them.
