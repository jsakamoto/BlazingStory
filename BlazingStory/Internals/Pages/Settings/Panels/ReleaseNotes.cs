using System.Text.Json.Serialization;

namespace BlazingStory.Internals.Pages.Settings.Panels;

internal sealed record ReleaseNoteSection(string Title, ReleaseNoteToken[][] Changes);

internal sealed record ReleaseNoteToken(string Type, string Text, string Value)
{
    internal string? Link
    {
        get
        {
            if ((this.Type == "issue" || this.Type == "pr") &&
                !string.IsNullOrEmpty(this.Value) && this.Value.All(c => c is >= '0' and <= '9'))
                return $"https://github.com/jsakamoto/BlazingStory/{(this.Type == "issue" ? "issues" : "pull")}/{this.Value}";

            if (this.Type == "user" && IsValidLogin(this.Value))
                return $"https://github.com/{this.Value}";

            return null;
        }
    }

    internal static bool IsValidLogin(string? login) =>
        !string.IsNullOrEmpty(login) && login.Length <= 39 &&
        login[0] != '-' && login[^1] != '-' && !login.Contains("--") &&
        login.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-');
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ReleaseNoteSection[]))]
internal partial class ReleaseNotesJsonContext : JsonSerializerContext;
