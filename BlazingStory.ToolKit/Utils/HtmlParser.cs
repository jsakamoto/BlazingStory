using System.Net;
using System.Text.RegularExpressions;

namespace BlazingStory.ToolKit.Utils;

internal static class HtmlParser
{
    // The HTML elements that never have a closing tag. The names are case-sensitive, so a component such as "Link" is not one of them.
    private static readonly HashSet<string> VoidElements = ["area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr"];

    private static readonly Regex TokenPattern = new(
        @"<(?<tag>\w[\w-]*)(?:\s+(?<name>[\w-]+)(?:=""(?<value>[^""]*)""|='(?<value>[^']*)'|=(?<value>[^>\s]+?)|(?<value>)))*?\s*(?<selfClosing>/)?>" +
        @"|</(?<closingTag>\w[\w-]*)>" +
        @"|<!--[\s\S]*?-->" +
        @"|(?<text>[^<]+|<)"); // A "<" that is not a part of a tag or a comment is also text.

    /// <summary>
    /// Parse the given HTML string into a list of elements and text nodes. If there is no element in it, returns an empty list.
    /// </summary>
    internal static List<HtmlElement> ParseMarkupString(string? html)
    {
        var root = new HtmlElement();
        var openElements = new Stack<HtmlElement>([root]);

        foreach (Match match in TokenPattern.Matches(html ?? ""))
        {
            var parent = openElements.Peek();

            if (match.Groups["tag"].Success)
            {
                var element = new HtmlElement { TagName = match.Groups["tag"].Value };
                foreach (var (name, value) in match.Groups["name"].Captures.Zip(match.Groups["value"].Captures))
                {
                    element.Attributes[name.Value] = WebUtility.HtmlDecode(value.Value);
                }

                parent.ChildNodes.Add(element);
                if (!match.Groups["selfClosing"].Success && !VoidElements.Contains(element.TagName)) openElements.Push(element);
            }
            else if (match.Groups["closingTag"].Success)
            {
                // A closing tag that doesn't match the current element is ignored.
                if (parent.TagName == match.Groups["closingTag"].Value) openElements.Pop();
            }
            else if (match.Groups["text"].Success)
            {
                parent.ChildNodes.Add(new HtmlElement { Text = match.Groups["text"].Value });
            }
        }

        return root.ChildNodes.Any(node => node.TagName is not null) ? root.ChildNodes : [];
    }
}

/// <summary>
/// This class represents an HTML tag, or a text node when the <see cref="TagName"/> is null.
/// </summary>
internal class HtmlElement
{
    public string? TagName { get; set; }
    public Dictionary<string, string> Attributes { get; } = [];

    /// <summary>The text of a text node, as it was written.</summary>
    public string? Text { get; set; }

    /// <summary>The child elements and the text nodes, in the order they were written.</summary>
    public List<HtmlElement> ChildNodes { get; } = [];
}
