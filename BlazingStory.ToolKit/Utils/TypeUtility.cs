using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using BlazingStory.Abstractions;
using BlazingStory.ToolKit.Extensions;
using Microsoft.AspNetCore.Components;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.ToolKit.Utils;

/// <summary>
/// Utility class for type inspection and conversion operations.
/// </summary>
public static class TypeUtility
{
    // Without these, an empty list would be the same text as [""], and a list of one null would be the same text as null. An item cannot make them, because its "%" is escaped.
    internal const string EmptyCollectionText = "%empty";
    internal const string SingleNullCollectionText = "%28null)";

    /// <summary>
    /// Returns the display text of the given type as a C# language keyword, including enum values if applicable.
    /// </summary>
    /// <param name="type">The type to get the display text for.</param>
    public static IEnumerable<string> GetTypeDisplayText([DynamicallyAccessedMembers(PublicConstructors | PublicMethods | Interfaces)] Type type)
    {
        var (isNullable, isGeneric, primaryType, secondaryTypes) = TypeUtility.ExtractTypeStructure(type);
        if (primaryType.IsEnum)
        {
            yield return primaryType.Name + (isNullable ? "?" : "");
            foreach (var enumValue in Enum.GetValues(primaryType))
            {
                yield return $"\"{enumValue}\"";
            }
        }
        else if (isGeneric)
        {
#pragma warning disable IL2067 // Target parameter argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method. The parameter of method does not have matching annotations.
            var typeArguments = string.Join(", ", secondaryTypes.SelectMany(t => GetTypeDisplayText(t)));
#pragma warning restore IL2067 // Target parameter argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method. The parameter of method does not have matching annotations.
            yield return GetTypeNameAsLangKeyword(primaryType) + "<" + typeArguments + ">" + (isNullable ? "?" : "");
        }
        else
        {
            yield return GetTypeNameAsLangKeyword(primaryType) + (isNullable ? "?" : "");
        }
    }

    /// <summary>
    /// Extracts type structure of the given type.
    /// </summary>
    public static TypeStructure ExtractTypeStructure([DynamicallyAccessedMembers(PublicConstructors | PublicMethods | Interfaces)] Type type)
    {
        if (type.IsGenericTypeOf(typeof(Nullable<>)))
        {
#pragma warning disable IL2072 // Target parameter argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method. The return value of the source method does not have matching annotations.
            return new(isNullable: true, isGeneric: false, primaryType: type.GetGenericArguments().First(), secondaryTypes: []);
#pragma warning restore IL2072 // Target parameter argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method. The return value of the source method does not have matching annotations.
        }
        else if (type.IsGenericType)
        {
            return new(isNullable: false, isGeneric: true, primaryType: type, secondaryTypes: type.GetGenericArguments());
        }
        else return new(isNullable: false, isGeneric: false, primaryType: type, secondaryTypes: []);
    }

    /// <summary>
    /// Get name of the type as a C# language keyword.
    /// </summary>
    public static string GetTypeNameAsLangKeyword(Type type)
    {
        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => "bool",
            TypeCode.Byte => "byte",
            TypeCode.Char => "char",
            TypeCode.Decimal => "decimal",
            TypeCode.Double => "double",
            TypeCode.Int16 => "short",
            TypeCode.Int32 => "int",
            TypeCode.Int64 => "long",
            TypeCode.SByte => "sbyte",
            TypeCode.Single => "float",
            TypeCode.String => "string",
            TypeCode.UInt16 => "ushort",
            TypeCode.UInt32 => "uint",
            TypeCode.UInt64 => "ulong",
            _ => type.Name.Split('`').First()
        };
    }

    /// <summary>
    /// Try to convert the given string to the given type.<br/>
    /// (Most cases, this method uses for deserialize URL query parameters of iframe to component parameters.)
    /// </summary>
    /// <param name="targetTypeStructure">The structure of the type to convert to.</param>
    /// <param name="sourceString">The string to convert from.</param>
    /// <param name="convertedValue">The converted value if the conversion is successful.</param>
    /// <returns>True if the conversion is successful, otherwise false.</returns>
    public static bool TryConvertType(TypeStructure targetTypeStructure, string sourceString, out object? convertedValue) => TryConvertType(targetTypeStructure, sourceString, out convertedValue, formatProvider: null);

    /// <summary>
    /// Try to convert the given string to the given type.<br/>
    /// (Most cases, this method uses for deserialize URL query parameters of iframe to component parameters.)
    /// </summary>
    /// <param name="targetTypeStructure">The structure of the type to convert to.</param>
    /// <param name="sourceString">The string to convert from.</param>
    /// <param name="convertedValue">The converted value if the conversion is successful.</param>
    /// <param name="formatProvider">The format provider to use for parsing, if applicable.</param>
    /// <returns>True if the conversion is successful, otherwise false.</returns>
    public static bool TryConvertType(TypeStructure targetTypeStructure, string sourceString, out object? convertedValue, IFormatProvider? formatProvider)
    {
        var primaryType = targetTypeStructure.PrimaryType;

        // Both OR branches needed: IsNullable covers Nullable<T>, !IsValueType covers reference types.
        if (sourceString == "(null)" && (targetTypeStructure.IsNullable || !primaryType.IsValueType))
        {
            convertedValue = null;
            return true;
        }

        if (TryParseSimpleValue(primaryType, sourceString, formatProvider, out convertedValue)) return true;

        if (primaryType == typeof(RenderFragment))
        {
            convertedValue = sourceString.ToRenderFragment();
        }
        else if (primaryType.IsGenericTypeOf(typeof(RenderFragment<>)))
        {
            convertedValue = sourceString.ToRenderFragment(primaryType.GetGenericArguments()[0]);
        }
        else
        {
            var elementType = primaryType.IsArray ? primaryType.GetElementType() : IsListCompatibleType(primaryType) ? targetTypeStructure.SecondaryTypes[0] : null;
            if (elementType is not null && TryConvertItems(sourceString, elementType, out var items, formatProvider))
            {
                convertedValue = CreateCollection(primaryType, elementType, items);
            }
        }

        return convertedValue is not null;
    }

    /// <summary>
    /// Try to parse the given text as one simple value, such as a string, a number, a bool, or an enum. Unlike <see cref="TryConvertType(TypeStructure, string, out object?)"/>, it does not read the format of the URL, such as "(null)".
    /// </summary>
    /// <param name="type">The type to parse to. It must not be a <see cref="Nullable{T}"/>.</param>
    /// <param name="text">The text to parse.</param>
    /// <param name="formatProvider">The format provider to use for parsing, if applicable.</param>
    /// <param name="value">The parsed value, or <see langword="null"/> if the text cannot be parsed.</param>
    internal static bool TryParseSimpleValue([DynamicallyAccessedMembers(PublicMethods | Interfaces)] Type type, string text, IFormatProvider? formatProvider, [NotNullWhen(true)] out object? value)
    {
        value = null;
        if (type == typeof(string)) value = text;
        // The TryParse methods of bool and char that take a format provider are not public, so the reflection below cannot find them.
        else if (type == typeof(bool)) value = bool.TryParse(text, out var boolValue) ? boolValue : null;
        else if (type == typeof(char)) value = char.TryParse(text, out var charValue) ? charValue : null;
        else if (type.IsEnum) value = Enum.TryParse(type, text, out var enumValue) ? enumValue : null;
        else if (IsParsableType(type))
        {
            var tryParseMethod = type.GetMethod(nameof(IParsable<int>.TryParse), BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(IFormatProvider), type.MakeByRefType()]);
            var parameters = new object?[] { text, formatProvider, null };
            if (tryParseMethod?.Invoke(null, parameters) is true) value = parameters[2];
        }
        return value is not null;
    }

    /// <summary>
    /// Creates a collection that has the given items. It is an array if the collection type is an array, and a <see cref="List{T}"/> otherwise.
    /// </summary>
    /// <param name="collectionType">The type of the array, or a generic collection type that a <see cref="List{T}"/> can be assigned to.</param>
    /// <param name="elementType">The type of the items.</param>
    /// <param name="items">The items to put into the collection.</param>
    public static IList CreateCollection(Type collectionType, Type elementType, IReadOnlyList<object?> items)
    {
        if (collectionType.IsArray)
        {
            var array = Array.CreateInstance(elementType, items.Count);
            for (var i = 0; i < items.Count; i++) array.SetValue(items[i], i);
            return array;
        }

        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
        foreach (var item in items) list.Add(item);
        return list;
    }

    /// <summary>
    /// Try to convert each item of the given comma-separated string. It fails as a whole when an item cannot be converted, or when the item type is not a simple type, such as a number or a string.
    /// </summary>
    private static bool TryConvertItems(string sourceString, Type elementType, out object?[] items, IFormatProvider? formatProvider)
    {
        items = [];
#pragma warning disable IL2067, IL2072
        var elementStructure = ExtractTypeStructure(elementType);
        if (!elementStructure.PrimaryType.IsEnum && !IsParsableType(elementStructure.PrimaryType)) return false;
#pragma warning restore IL2067, IL2072

        if (sourceString == EmptyCollectionText || (sourceString == "" && elementType != typeof(string))) return true;

        var texts = sourceString.Split(',');
        var values = new object?[texts.Length];
        for (var i = 0; i < texts.Length; i++)
        {
            var text = texts[i].Replace("%2c", ",").Replace("%28", "(").Replace("%25", "%");
            if (!TryConvertType(elementStructure, text, out values[i], formatProvider)) return false;
        }

        items = values;
        return true;
    }

    /// <summary>
    /// Returns whether the given type is <see cref="List{T}"/> or a generic collection interface assignable from <see cref="List{T}"/>,
    /// such as <see cref="IEnumerable{T}"/>, <see cref="ICollection{T}"/>, <see cref="IList{T}"/>,
    /// <see cref="IReadOnlyCollection{T}"/>, or <see cref="IReadOnlyList{T}"/>.
    /// </summary>
    private static bool IsListCompatibleType(Type type) => GetOpenType(type) is var openType
        && (openType == typeof(List<>)
            || openType == typeof(IEnumerable<>)
            || openType == typeof(ICollection<>)
            || openType == typeof(IList<>)
            || openType == typeof(IReadOnlyCollection<>)
            || openType == typeof(IReadOnlyList<>));

    /// <summary>
    /// Returns whether the given type implements <see cref="IParsable{TSelf}"/>.
    /// </summary>
    public static bool IsParsableType([DynamicallyAccessedMembers(Interfaces)] Type type)
    {
        return type.GetInterfaces().Any(i => i.IsGenericTypeOf(typeof(IParsable<>)));
    }

    /// <summary>
    /// Returns whether the given type is a numeric type.
    /// </summary>
    public static bool IsNumericType(Type type) => Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;

    /// <summary>
    /// Returns whether the given type is a decimal point type.
    /// </summary>
    public static bool IsDecimalPointType(Type type) => Type.GetTypeCode(type) is TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

    /// <summary>
    /// Get open type of the given type.<br/>
    /// When you pass the `List&lt;T&gt;` type, this method returns `List&lt;&gt;`.
    /// </summary>
    public static Type GetOpenType(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;

    /// <summary>
    /// Returns whether the given object is a plain object type that should be serialized as a JSON object, like '{"foo":123,"bar:456}}'.
    /// </summary>
    public static bool IsPlainObjectType(Type type) => !type.IsValueType && !typeof(IEnumerable).IsAssignableFrom(type); // Strings, arrays, lists, and dictionaries are all IEnumerable.
}
