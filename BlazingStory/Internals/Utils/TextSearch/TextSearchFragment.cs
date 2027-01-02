namespace BlazingStory.Internals.Utils.TextSearch;

internal record TextSearchFragment(TextSearchFragmentType Type, string Text)
{
    internal static IEnumerable<TextSearchFragment> CreateFragments(string text, IEnumerable<string> keywords)
    {
        // Mark every character that is a part of a keyword, and then cut the text where the mark changes.
        var matched = new bool[text.Length];
        foreach (var keyword in keywords)
        {
            for (var i = text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase); i != -1; i = text.IndexOf(keyword, i + 1, StringComparison.OrdinalIgnoreCase))
            {
                Array.Fill(matched, true, i, keyword.Length);
            }
        }

        var fragments = new List<TextSearchFragment>();
        var begin = 0;
        for (var end = 1; end <= text.Length; end++)
        {
            if (end < text.Length && matched[end] == matched[begin]) continue;
            fragments.Add(new(matched[begin] ? TextSearchFragmentType.Match : TextSearchFragmentType.None, text[begin..end]));
            begin = end;
        }

        return fragments.Count > 0 ? fragments : [new(TextSearchFragmentType.None, text)];
    }
}
