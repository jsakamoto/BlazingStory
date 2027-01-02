namespace BlazingStory.ToolKit.Utils;

/// <summary>
/// Utility class for handling URL parameters.
/// </summary>
public static class UriParameterKit
{
    /// <summary>
    /// Encodes key-value pairs into one text such as "Flag:True;Width:640", the same form as the "args" query parameter of Storybook. Each key and value is URL-escaped, but the ":" and ";" between them are not.
    /// </summary>
    /// <param name="keyValues">The key-value pairs to encode.</param>
    public static string EncodeKeyValues<TValue>(IReadOnlyDictionary<string, TValue>? keyValues)
    {
        if (keyValues == null) return "";
        return string.Join(';', keyValues.Select(kv => Uri.EscapeDataString(kv.Key) + ":" + Uri.EscapeDataString(kv.Value?.ToString() ?? "")));
    }

    /// <summary>
    /// Decodes a text that <see cref="EncodeKeyValues{TValue}"/> made into a dictionary of key-value pairs.
    /// </summary>
    /// <param name="text">The encoded string to decode.</param>
    public static IReadOnlyDictionary<string, string> DecodeKeyValues(string? text)
    {
        return (text ?? "").Split(';')
            .Where(chunk => !string.IsNullOrEmpty(chunk))
            .Select(chunk => chunk.Split(':'))
            .ToDictionary(
                chunk => Uri.UnescapeDataString(chunk[0]),
                chunk => Uri.UnescapeDataString(chunk[1]));
    }

    /// <summary>
    /// Appends the given parameters as a query string to the given URI. To keep the ":" and ";" of <see cref="EncodeKeyValues{TValue}"/> readable, it does not escape the reserved characters of a URL, such as "&amp;", "=", "#", and "+".
    /// </summary>
    /// <param name="uri">The base URI.</param>
    /// <param name="parameters">The query parameters to append. If a value can have a reserved character, escape it before you pass it, and unescape it once more after you read it from the query string.</param>
    public static string GetUri(string uri, IReadOnlyDictionary<string, object?>? parameters)
    {
        if (parameters == null) return uri;
        // Do not replace it with Uri.EscapeDataString, which also escapes ":" and ";". See docs/design/preview-url-format.md.
#pragma warning disable SYSLIB0013 // Type or member is obsolete
        var searchText = string.Join('&', parameters.Select(kv => Uri.EscapeUriString(kv.Key) + "=" + Uri.EscapeUriString(kv.Value?.ToString() ?? "")));
#pragma warning restore SYSLIB0013 // Type or member is obsolete
        if (string.IsNullOrEmpty(searchText)) return uri;

        return uri + "?" + searchText;
    }
}
