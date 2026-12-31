using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazingStory.ToolKit.Utils;

internal static class HtmlParserToRenderFragment
{
    /// <summary>
    /// Convert the given string to <see cref="RenderFragment" />.
    /// </summary>
    /// <param name="internalValue">
    /// The string content what is the <see cref="RenderFragment" /> will render.
    /// </param>
    /// <returns>
    /// The <see cref="RenderFragment" /> that will render the given string content.
    /// </returns>
    internal static RenderFragment ToRenderFragment(this string? internalValue)
    {
        var nodes = HtmlParser.ParseMarkupString(internalValue);
        return nodes.Count > 0 ? ToRenderFragment(nodes) : builder => builder.AddMarkupContent(0, internalValue);
    }

    private static RenderFragment ToRenderFragment(IEnumerable<HtmlElement> nodes) => builder =>
    {
        var sequence = 0;
        foreach (var node in nodes)
        {
            RenderNode(builder, node, ref sequence);
        }
    };

    /// <summary>
    /// Convert the given string to <see cref="RenderFragment&lt;TValue&gt;" />.
    /// </summary>
    /// <param name="argumentType">
    /// The type argument of <see cref="RenderFragment&lt;TValue&gt;" />.
    /// </param>
    /// <param name="text">
    /// The string content what is the <see cref="RenderFragment&lt;TValue&gt;" /> will render.
    /// </param>
    /// <returns>
    /// The <see cref="RenderFragment&lt;TValue&gt;" /> that will render the given string content.
    /// </returns>
    internal static object ToRenderFragment(this string text, Type argumentType)
    {
        return ToGenericRenderFragment(text.ToRenderFragment(), argumentType);
    }

    private static object ToGenericRenderFragment(RenderFragment fragment, Type argumentType)
    {
        var delegateType = typeof(RenderFragment<>).MakeGenericType(argumentType);
        return Expression.Lambda(delegateType, Expression.Constant(fragment), Expression.Parameter(argumentType)).Compile();
    }

    [SuppressMessage("Trimming", "IL2072:Target parameter argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method. The return value of the source method does not have matching annotations.", Justification = "<Pending>")]
    private static void RenderNode(RenderTreeBuilder builder, HtmlElement node, ref int sequence)
    {
        // If there's no tag name, it is a text node, so just render its text
        if (node.TagName is null)
        {
            builder.AddMarkupContent(sequence++, node.Text);
            return;
        }

        var componentType = node.TagName.IsHtmlTag() ? null :
            ComponentExtensions.FindComponentType(node.TagName) ?? (node.TagName == nameof(EditForm) ? typeof(EditForm) : null);

        if (componentType is null)
        {
            RenderHtmlElement(builder, node, node.TagName, ref sequence);
        }
        else
        {
            RenderBlazorComponent(builder, node, componentType, ref sequence);
        }
    }

    private static void RenderHtmlElement(RenderTreeBuilder builder, HtmlElement element, string tagName, ref int sequence)
    {
        builder.OpenElement(sequence++, tagName);

        foreach (var (name, value) in element.Attributes)
        {
            builder.AddAttribute(sequence++, name, value);
        }

        foreach (var node in element.ChildNodes)
        {
            RenderNode(builder, node, ref sequence);
        }

        builder.CloseElement();
    }

    private static void RenderBlazorComponent(RenderTreeBuilder builder, HtmlElement element, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type componentType, ref int sequence)
    {
        builder.OpenComponent(sequence++, componentType);

        foreach (var (name, value) in element.Attributes)
        {
            if (componentType == typeof(EditForm) && name == nameof(EditForm.Model))
            {
                builder.AddAttribute(sequence++, nameof(EditContext), new EditContext(value));
            }
            else
            {
                // Blazor ignores the case of parameter names.
                var parameterType = componentType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)?.PropertyType;
                builder.AddAttribute(sequence++, name, ConvertAttributeValue(value, parameterType));
            }
        }

        // A child element that has the name of a RenderFragment parameter is the content of that parameter. The rest is the "ChildContent".
        var slots = element.ChildNodes
            .Where(node => node.TagName is not null && RenderFragmentKit.IsRenderFragment(componentType.GetProperty(node.TagName)?.PropertyType))
            .ToArray();

        AddFragmentParameter(builder, componentType, "ChildContent", [.. element.ChildNodes.Except(slots)], ref sequence);
        foreach (var slot in slots)
        {
            AddFragmentParameter(builder, componentType, slot.TagName!, slot.ChildNodes, ref sequence);
        }

        builder.CloseComponent();
    }

    private static void AddFragmentParameter(RenderTreeBuilder builder, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type componentType, string name, List<HtmlElement> nodes, ref int sequence)
    {
        if (nodes.All(node => node.TagName is null && string.IsNullOrWhiteSpace(node.Text))) return;

        var parameterType = componentType.GetProperty(name)?.PropertyType;
        if (parameterType is null || !RenderFragmentKit.IsRenderFragment(parameterType)) return;

        var fragment = ToRenderFragment(nodes);
        builder.AddAttribute(sequence++, name, parameterType == typeof(RenderFragment) ? fragment : ToGenericRenderFragment(fragment, parameterType.GetGenericArguments()[0]));
    }

    private static object? ConvertAttributeValue(string value, Type? parameterType)
    {
        if (parameterType is null) return value;
        if (TryParseAttributeValue(value, parameterType, out var parsedValue)) return parsedValue;
        if (parameterType == typeof(RenderFragment)) return value.ToRenderFragment();
        if (RenderFragmentKit.IsRenderFragment(parameterType)) return value.ToRenderFragment(parameterType.GetGenericArguments()[0]);
        return value;
    }

    /// <summary>
    /// Try to parse the given attribute value to the target type.
    /// </summary>
    /// <param name="value">
    /// The attribute value to parse.
    /// </param>
    /// <param name="targetType">
    /// The target type to parse the attribute value.
    /// </param>
    /// <param name="parsedValue">
    /// The parsed value.
    /// </param>
    /// <returns>
    /// If the attribute value is successfully parsed to the target type, returns true. Otherwise, false.
    /// </returns>
    private static bool TryParseAttributeValue(string? value, Type targetType, out object? parsedValue)
    {
        parsedValue = null;

        if (value == null)
        {
            if (targetType.IsValueType && Nullable.GetUnderlyingType(targetType) == null)
            {
                return false; // Cannot assign null to non-nullable value type
            }
            return true; // null is valid for reference types and nullable value types
        }

        try
        {
            if (targetType == typeof(string))
            {
                parsedValue = value;
                return true;
            }
            if (targetType == typeof(int) && int.TryParse(value, out var intValue))
            {
                parsedValue = intValue;
                return true;
            }
            if (targetType == typeof(bool) && bool.TryParse(value is "" ? "true" : value, out var boolValue))
            {
                parsedValue = boolValue;
                return true;
            }
            if (targetType == typeof(double) && double.TryParse(value, out var doubleValue))
            {
                parsedValue = doubleValue;
                return true;
            }
            if (targetType == typeof(decimal) && decimal.TryParse(value, out var decimalValue))
            {
                parsedValue = decimalValue;
                return true;
            }
            if (targetType == typeof(float) && float.TryParse(value, out var floatValue))
            {
                parsedValue = floatValue;
                return true;
            }
            if (targetType == typeof(long) && long.TryParse(value, out var longValue))
            {
                parsedValue = longValue;
                return true;
            }
            if (targetType == typeof(short) && short.TryParse(value, out var shortValue))
            {
                parsedValue = shortValue;
                return true;
            }
            if (targetType == typeof(byte) && byte.TryParse(value, out var byteValue))
            {
                parsedValue = byteValue;
                return true;
            }
            if (targetType == typeof(char) && char.TryParse(value, out var charValue))
            {
                parsedValue = charValue;
                return true;
            }
            if (targetType == typeof(DateTime) && DateTime.TryParse(value, out var dateTimeValue))
            {
                parsedValue = dateTimeValue;
                return true;
            }
            if (targetType == typeof(TimeSpan) && TimeSpan.TryParse(value, out var timeSpanValue))
            {
                parsedValue = timeSpanValue;
                return true;
            }
            if (targetType == typeof(Guid) && Guid.TryParse(value, out var guidValue))
            {
                parsedValue = guidValue;
                return true;
            }
            if (targetType == typeof(Uri))
            {
                parsedValue = new Uri(value, UriKind.RelativeOrAbsolute);
                return true;
            }
            if (targetType == typeof(Version) && Version.TryParse(value, out var versionValue))
            {
                parsedValue = versionValue;
                return true;
            }
            if (targetType.IsEnum && Enum.TryParse(targetType, value, out var enumValue))
            {
                parsedValue = enumValue;
                return true;
            }
        }
        catch
        {
            // Log or handle parsing error
        }

        return false; // If parsing fails
    }
}
