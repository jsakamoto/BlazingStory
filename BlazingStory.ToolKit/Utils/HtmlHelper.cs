namespace BlazingStory.ToolKit.Utils;

/// <summary>
/// This class contains extension methods for the HTML elements.
/// </summary>
internal static class HtmlHelper
{
    private static readonly HashSet<string> HtmlTags = new(StringComparer.OrdinalIgnoreCase)
    {
        // Document metadata
        "html", "head", "title", "base", "link", "meta", "style", "script", "noscript",

        // Sections
        "body", "section", "nav", "article", "aside", "h1", "h2", "h3", "h4", "h5", "h6",
        "header", "footer", "address", "main", "figure", "figcaption",

        // Grouping content
        "p", "hr", "pre", "blockquote", "ol", "ul", "li", "dl", "dt", "dd", "div",

        // Text-level semantics
        "a", "em", "strong", "small", "s", "cite", "q", "dfn", "abbr", "data", "time",
        "code", "var", "samp", "kbd", "sub", "sup", "i", "b", "u", "mark", "ruby",
        "rt", "rp", "bdi", "bdo", "span", "br", "wbr", "ins", "del",

        // Embedded content
        "picture", "source", "img", "iframe", "embed", "object", "param", "video",
        "audio", "track", "map", "area", "canvas", "math", "svg",

        // Table content
        "table", "caption", "colgroup", "col", "tbody", "thead", "tfoot", "tr", "td",
        "th",

        // Forms
        "form", "fieldset", "legend", "label", "input", "button", "select",
        "datalist", "optgroup", "option", "textarea", "output", "progress", "meter",

        // Interactive elements
        "details", "summary", "dialog", "menu", "menuitem",

        // Scripting
        "template",

        // Deprecated tags
        "applet", "acronym", "bgsound", "dir", "frame", "frameset", "noframes",
        "isindex", "keygen", "listing", "marquee", "nextid", "plaintext",
        "rb", "rtc", "strike", "xmp", "big", "blink", "center", "font", "spacer",
        "tt", "basefont", "u1", "u2", "u3", "nobr", "noembed",
        "layer", "ilayer", "nolayer"
    };

    internal static bool IsHtmlTag(this string tagName) => HtmlTags.Contains(tagName);
}
