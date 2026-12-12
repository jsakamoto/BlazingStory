// Checks the npm packages of the VRT project template, and opens, updates, or closes an issue about them.
// Run it from the repository root. Pass --dry-run to only print the result.
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

const string TemplateDir = "ProjectTemplate/Content/BlazingStoryVRT";
const string IssueTitle = "Update the npm packages of the Blazing Story VRT project template";

var dryRun = args.Contains("--dry-run");
using var http = new HttpClient();
var outdated = new List<(string Name, string File, string Current, string Latest)>();

// The "//#if" lines for "dotnet new" are JSON comments.
var packageJson = JsonNode.Parse(
    File.ReadAllText(Path.Combine(TemplateDir, "package.json")),
    documentOptions: new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;

foreach (var (name, node) in packageJson["devDependencies"]!.AsObject())
{
    var current = (string)node!;
    var latest = await GetLatestVersionAsync(name);
    // A caret range already takes new minor versions, so only a new major version counts.
    var isOutdated = current.StartsWith('^') ? Major(current[1..]) < Major(latest) : current != latest;
    if (isOutdated) outdated.Add((name, "package.json", current, latest));
}

// The tag of the Playwright image must match the version of @playwright/test.
var devcontainer = File.ReadAllText(Path.Combine(TemplateDir, ".devcontainer/devcontainer.json"));
var imageTag = Regex.Match(devcontainer, @"mcr\.microsoft\.com/playwright:v([^-""]+)");
if (!imageTag.Success) throw new InvalidOperationException("The Playwright image is not found in devcontainer.json.");
var latestPlaywright = await GetLatestVersionAsync("@playwright/test");
if (imageTag.Groups[1].Value != latestPlaywright)
{
    outdated.Add(("mcr.microsoft.com/playwright", ".devcontainer/devcontainer.json", imageTag.Groups[1].Value, latestPlaywright));
}

var issues = JsonNode.Parse(Gh(["issue", "list", "--state", "open", "--search", $"\"{IssueTitle}\" in:title", "--json", "number,title"]))!.AsArray();
var issueNumber = issues.FirstOrDefault(issue => (string?)issue!["title"] == IssueTitle)?["number"]?.ToString();

if (outdated.Count == 0)
{
    Console.WriteLine("All npm packages of the template are up to date.");
    if (issueNumber is not null) GhWrite(["issue", "close", issueNumber, "--comment", "All npm packages of the template are up to date now, so this issue is closed."]);
    return;
}

var body = $"""
    Some npm packages of the Blazing Story VRT project template (`{TemplateDir}`) have newer versions.

    | Package | File | Current | Latest |
    |---|---|---|---|
    {string.Join("\n", outdated.Select(p => $"| `{p.Name}` | `{p.File}` | `{p.Current}` | `{p.Latest}` |"))}

    A package with a caret range (`^`) is listed only when a new major version is out.
    When you update `@playwright/test`, change the tag of the Playwright image in `.devcontainer/devcontainer.json` to the same version.

    The `vrt-template-deps` workflow opened this issue. It updates this list every week, and it closes this issue when all packages are up to date.
    """;
Console.WriteLine(body);
GhWrite(issueNumber is null
    ? ["issue", "create", "--title", IssueTitle, "--body", body]
    : ["issue", "edit", issueNumber, "--body", body]);

async Task<string> GetLatestVersionAsync(string name)
{
    var json = await http.GetStringAsync($"https://registry.npmjs.org/{name}/latest");
    return (string)JsonNode.Parse(json)!["version"]!;
}

static int Major(string version) => int.Parse(version.Split('.')[0]);

static string Gh(string[] ghArgs)
{
    var result = Process.RunAndCaptureText("gh", ghArgs);
    if (result.ExitStatus.ExitCode != 0) throw new InvalidOperationException($"gh {ghArgs[0]} {ghArgs[1]} failed.\n{result.StandardError}");
    return result.StandardOutput;
}

void GhWrite(string[] ghArgs)
{
    if (dryRun) Console.WriteLine($"[dry-run] gh {ghArgs[0]} {ghArgs[1]} {(issueNumber ?? "")}");
    else Gh(ghArgs);
}
