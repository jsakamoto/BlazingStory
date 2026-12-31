using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using BlazingStory.Abstractions;
using BlazingStory.Internals.Models;
using BlazingStory.ToolKit.Extensions;
using BlazingStory.ToolKit.Utils;

namespace BlazingStory.Internals.Services.Docs;

using Arguments = IReadOnlyDictionary<string, object?>;

/// <summary>
/// Provides the source code of the stories from the razor files.
/// </summary>
internal static class StoriesRazorSource
{
    /// <summary>
    /// Gets the source code of the given story.
    /// </summary>
    internal static ValueTask<string> GetSourceCodeAsync(IStory story)
    {
        // The "_BS_EmbedStoryTemplates" MSBuild target embeds the resource, a JSON object that maps story names to template markups.
        const string prefix = "BlazingStory.StoryTemplates/";
        var type = story.StoriesRazorDescriptor.TypeOfStoriesRazor;
        var assembly = type.Assembly;

        // Fall back to the class name alone, in case the build computed a namespace that differs from the Razor compiler's.
        var resName = prefix + type.FullName;
        if (assembly.GetManifestResourceInfo(resName) == null && assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix) && n.EndsWith("." + type.Name)).ToArray() is [var onlyOne]) resName = onlyOne;

        using var resStream = assembly.GetManifestResourceStream(resName);
        if (resStream == null) return ValueTask.FromResult("");
        using var templates = JsonDocument.Parse(resStream);
        var template = templates.RootElement.TryGetProperty(story.Name, out var value) ? value.GetString() : null;
        return ValueTask.FromResult(template ?? "");
    }

    internal class UpdateSourceContext
    {
        public readonly IEnumerable<IComponentParameter> Parameters;
        public readonly string ComponentTagPattern;
        public readonly IServiceProvider? Services;
        public UpdateSourceContext(IEnumerable<IComponentParameter> parameters, string componentTagPattern, IServiceProvider? services)
        {
            this.Parameters = parameters;
            this.ComponentTagPattern = componentTagPattern;
            this.Services = services;
        }

        public bool IsRenderFragmentParam(string paramName)
        {
            return this.Parameters.TryGetByName(paramName, out var paramInfo) && RenderFragmentKit.IsRenderFragment(paramInfo.Type);
        }
    }

    /// <summary>
    /// Updates the source code of the given story with the arguments of the given story.
    /// </summary>
    /// <param name="story">The story to update the source code.</param>
    /// <param name="codeText">The source code of the story to update.</param>
    /// <param name="services">The service provider of the app, for the components in the render fragments of the arguments.</param>
    /// <returns></returns>
    internal static async ValueTask<string> UpdateSourceTextWithArgumentAsync(IStory story, string codeText, IServiceProvider? services = null)
    {
        var componentTagPattern = CreateComponentTagPattern(story);
        var context = new UpdateSourceContext(story.Context.Parameters, componentTagPattern, services);
        return await UpdateSourceTextWithArgumentAsync(context, codeText, story.Context.Args, hasAtAttributeOnce: false);
    }

    private static string CreateComponentTagPattern(IStory story)
    {
        var fullName = story.ComponentType.FullName ?? "";
        var typeParamsIndex = fullName.IndexOf('`');
        var componentTypeName = typeParamsIndex == -1 ? fullName : fullName.Substring(0, typeParamsIndex);
        var componentTypeNameFragments = componentTypeName.Split('.');
        var componentTagCandidates = componentTypeNameFragments
            .Reverse()
            .Aggregate(seed: new List<string>(), (list, fragment) =>
            {
                list.Add(list.Any() ? fragment + "\\." + list.Last() : fragment); return list;
            });
        return $"({string.Join('|', componentTagCandidates)})";
    }

    internal class TagMatch
    {
        public readonly Match OpenTag;
        public readonly Group Attrs;
        public readonly Match? CloseTag;
        public readonly Match ArgsAttr;
        public readonly MatchCollection Parameters;

        public TagMatch(Match openTag, Group attrs, Match? closeTag, Match argsAttr, MatchCollection parameters)
        {
            this.OpenTag = openTag;
            this.Attrs = attrs;
            this.CloseTag = closeTag;
            this.ArgsAttr = argsAttr;
            this.Parameters = parameters;
        }
    }

    private static bool TryTagMatch(UpdateSourceContext context, string codeText, bool hasAtAttributeOnce, [NotNullWhen(true)] out TagMatch? tagMatch)
    {
        tagMatch = null;
        var openTag = Regex.Match(codeText, $"(?<indent>[ \\t]*)<(?<tagName>{context.ComponentTagPattern})((?<attrs>\\s+[^>]*))?>");
        if (!openTag.Success) return false;
        var attrs = openTag.Groups["attrs"];
        var closeTag = attrs.Value.EndsWith('/') ? null : Regex.Match(codeText, $"</{openTag.Groups["tagName"].Value}>");

        var argsAttr = Regex.Match(attrs.Value, "@attributes=(\"\\w+\\.Args\"|'\\w+\\.Args')");
        if (!argsAttr.Success && !hasAtAttributeOnce) return false;
        var parameters = Regex.Matches(attrs.Value, "(?<gap>\\s+)(?<name>[@\\w]+)=(?<quote>\"|')");

        tagMatch = new TagMatch(openTag, attrs, closeTag, argsAttr, parameters);
        return true;
    }

    private static async ValueTask<string> UpdateSourceTextWithArgumentAsync(UpdateSourceContext context, string codeText, Arguments args, bool hasAtAttributeOnce = true)
    {
        // "        <ButtonComponent       Text="Hello" @attributes=\"context.Args\" />"
        //  ~~~~~~~~ ~~~~~~~~~~~~~~~ ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
        //  ↑ indent  ↑ tagName                    ↑ attrs
        if (!TryTagMatch(context, codeText, hasAtAttributeOnce, out var tagMatch)) return codeText;

        // Update parameters
        if (tagMatch.ArgsAttr.Success)
        {
            for (var i = 0; i < tagMatch.Parameters.Count; i++)
            {
                if (!TryUpdateCodeText(context, codeText, tagMatch, args, i, out var updatedCodeText, out var nextArgs)) continue;
                return await UpdateSourceTextWithArgumentAsync(context, updatedCodeText, nextArgs);
            }
        }

        // Update render fragments
        return await UpdateRenderFragmentsAsync(context, codeText, tagMatch, args);
    }

    private static bool TryUpdateCodeText(UpdateSourceContext context, string codeText, TagMatch tagMatch, Arguments args, int i, [NotNullWhen(true)] out string? updatedCodeText, [NotNullWhen(true)] out Arguments? nextArgs)
    {
        var parameter = tagMatch.Parameters[i];
        var paramName = parameter.Groups["name"];
        var endIndex = (i + 1 < tagMatch.Parameters.Count) ? tagMatch.Parameters[i + 1].Index : tagMatch.Attrs.Value.LastIndexOf(parameter.Groups["quote"].Value) + 1;

        if (paramName.Value == "@attributes")
        {
            var firstParam = tagMatch.Parameters[0];
            var indent = tagMatch.OpenTag.Groups["indent"];
            var attrIndentSrc = codeText.Substring(indent.Index, tagMatch.Attrs.Index + firstParam.Groups["name"].Index - indent.Index);
            var attrIndent = Regex.Replace(attrIndentSrc, "[^\\s]", " ");

            var trailingParamNames = tagMatch.Parameters.Skip(i + 1).Select(p => p.Groups["name"].Value).ToArray();
            var availableArgs = args.Exclude(trailingParamNames);
            var argString = ArgumentsToAttributeStrings(context, availableArgs)
                .Select((attr, index) => (attr, index))
                .Select(x => (x.index == 0 && i == 0) ? x.attr : attrIndent + x.attr)
                .ToArray();

            updatedCodeText = string.Concat(
                codeText.Substring(0, tagMatch.Attrs.Index + parameter.Index),
                argString.Any() ? (i == 0 ? parameter.Groups["gap"].Value : "\n") : "",
                string.Join('\n', argString),
                codeText.Substring(tagMatch.Attrs.Index + endIndex));

            nextArgs = args.Exclude(trailingParamNames);

            return true;
        }

        else
        {
            if (!args.TryGetValue(paramName.Value, out var value)) { updatedCodeText = null; nextArgs = null; return false; }

            if (context.IsRenderFragmentParam(paramName.Value))
            {
                updatedCodeText = string.Concat(
                      codeText.Substring(0, tagMatch.Attrs.Index + parameter.Groups["gap"].Index),
                      codeText.Substring(tagMatch.Attrs.Index + endIndex));
                nextArgs = args;
            }
            else
            {
                var argString = ConvertArgToString(paramName.Value, value, parameter.Groups["quote"].Value);
                updatedCodeText = string.Concat(
                      codeText.Substring(0, tagMatch.Attrs.Index + paramName.Index),
                      argString,
                      codeText.Substring(tagMatch.Attrs.Index + endIndex));
                nextArgs = args.Exclude(paramName.Value);
            }

            return true;
        }
    }

    private static async ValueTask<string> UpdateRenderFragmentsAsync(UpdateSourceContext context, string codeText, TagMatch tagMatch, Arguments args)
    {
        var renderFragmentArgs = args.Where(item => context.IsRenderFragmentParam(item.Key)).ToArray();

        var childContent = tagMatch.CloseTag == null ? "" : codeText.Substring(tagMatch.OpenTag.Index + tagMatch.OpenTag.Length, tagMatch.CloseTag.Index - (tagMatch.OpenTag.Index + tagMatch.OpenTag.Length));
        var childContentIsEmpty = childContent == "" ? true : Regex.IsMatch(childContent, "^\\s*$", RegexOptions.Singleline);

        var renderFragmentKeys = childContentIsEmpty ? new() :
            renderFragmentArgs
            .Where(arg => Regex.IsMatch(childContent, $"<{arg.Key}>.*</{arg.Key}>", RegexOptions.Singleline))
            .Select(arg => arg.Key)
            .ToHashSet();

        if (!childContentIsEmpty && !renderFragmentKeys.Any()) return codeText;

        var indent = tagMatch.OpenTag.Groups["indent"].Value;
        var indentChild = indent + "    ";
        var childContentLines = new StringBuilder();
        foreach (var arg in renderFragmentArgs)
        {
            if (renderFragmentKeys.Contains(arg.Key)) continue;

            var text = await RenderFragmentKit.TryToMarkupStringAsync(arg.Value, services: context.Services);

            if (arg.Key == "ChildContent" && renderFragmentArgs.Length == 1)
            {
                childContentLines.Append(indentChild + text + "\n");
            }
            else
            {
                childContentLines.Append(indentChild + "<" + arg.Key + ">\n");
                childContentLines.Append(indentChild + "    " + text + "\n");
                childContentLines.Append(indentChild + "</" + arg.Key + ">\n");
            }
        }

        if (childContentLines.Length > 0)
        {
            if (tagMatch.CloseTag == null)
            {
                return string.Concat(
                    codeText.Substring(0, tagMatch.Attrs.Index + tagMatch.Attrs.Length - 1).TrimEnd(), ">\n",
                    childContentLines.ToString(),
                    indent, "</", tagMatch.OpenTag.Groups["tagName"].Value, ">",
                    codeText.Substring(tagMatch.OpenTag.Index + tagMatch.OpenTag.Length));
            }
            else
            {
                return string.Concat(
                    codeText.Substring(0, tagMatch.OpenTag.Index + tagMatch.OpenTag.Length), "\n",
                    childContentLines.ToString(),
                    childContent.TrimStart('\r', '\n'),
                    codeText.Substring(tagMatch.CloseTag.Index).TrimStart('\r', '\n'));
            }
        }

        return codeText;
    }

    private static IEnumerable<string> ArgumentsToAttributeStrings(UpdateSourceContext context, Arguments args)
    {
        foreach (var param in context.Parameters)
        {
            if (RenderFragmentKit.IsRenderFragment(param.Type)) continue;
            if (!args.TryGetValue(param.Name, out var value)) continue;
            yield return ConvertArgToString(param.Name, value);
        }
    }

    private static string ConvertArgToString(string name, object? value, string quote = "\"")
    {
        var valueString = value switch
        {
            bool b => b ? "true" : "false",
            Enum e => e.GetType().Name + "." + e,
            // Razor cannot convert a string literal to these types, so write C# expressions that compile.
            DateOnly d => $"@(new DateOnly({d.Year}, {d.Month}, {d.Day}))",
            TimeOnly t => $"@(new TimeOnly({t.Hour}, {t.Minute}, {t.Second}{Millisecond(t.Millisecond)}))",
            DateTime dt => $"@(new DateTime({DateTimeArgs(dt)}))",
            DateTimeOffset o => $"@(new DateTimeOffset({DateTimeArgs(o.DateTime)}, {OffsetExpression(o.Offset)}))",
            _ => value?.ToString() ?? "null"
        };

        return $"{name}={quote}{HtmlEncoder.Default.Encode(valueString)}{quote}";
    }

    private static string Millisecond(int millisecond) => millisecond == 0 ? "" : $", {millisecond}";

    private static string DateTimeArgs(DateTime dt) => $"{dt.Year}, {dt.Month}, {dt.Day}, {dt.Hour}, {dt.Minute}, {dt.Second}{Millisecond(dt.Millisecond)}";

    private static string OffsetExpression(TimeSpan offset) => offset.Ticks % TimeSpan.TicksPerHour == 0
        ? $"TimeSpan.FromHours({offset.Hours})"
        : $"TimeSpan.FromMinutes({(int)offset.TotalMinutes})";
}
