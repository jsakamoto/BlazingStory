using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlazingStory.ToolKit.Utils;
using Microsoft.AspNetCore.Components;
using static System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes;

namespace BlazingStory.Addons.BuiltIns.Panel.Actions;

/// <summary>
/// A <see cref="JsonConverter{T}"/> that gracefully handles unsupported types and cyclic references by writing a descriptive string instead of throwing.
/// </summary>
internal class JsonFallbackConverter<[DynamicallyAccessedMembers(PublicProperties)] T> : JsonConverter<T>
{
    /// <summary>
    /// Read is not supported; always throws <see cref="NotSupportedException"/>.
    /// </summary>
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException();

    private readonly Stack<object> _visited;

    /// <summary>
    /// Initializes a new instance of <see cref="JsonFallbackConverter{T}"/> with an optional shared visited-object stack for cyclic-reference tracking.
    /// </summary>
    /// <param name="visited">An existing stack of visited objects to detect cycles, or <c>null</c> to create a new one.</param>
    public JsonFallbackConverter(Stack<object>? visited = null)
    {
        this._visited = visited ?? new();
    }

    private const string _fallbackMessageFormat = "Serialization of {0} is not supported.";

#pragma warning disable IL2026, IL2027, IL2067, IL2070, IL2072
    /// <summary>
    /// Serializes <paramref name="value"/> to JSON, substituting unsupported or cyclic values with a descriptive fallback string.
    /// </summary>
    /// <param name="writer">The writer to serialize into.</param>
    /// <param name="value">The value to serialize.</param>
    /// <param name="options">The serializer options in effect.</param>
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        // Use the type of the value, because T can be "object" or a nullable type.
        var type = value?.GetType();
        var typeCode = Type.GetTypeCode(type);

        // Serialize null-thy values
        if (value is null || type is null || typeCode is TypeCode.DBNull)
        {
            writer.WriteNullValue();
            return;
        }

        // Serialize primitive types directly
        switch (value)
        {
            case DateTime d:
                writer.WriteStringValue(d.ToUniversalTime().ToString("o"));
                return;
            case DateTimeOffset d:
                writer.WriteStringValue(d.UtcDateTime.ToString("o"));
                return;
            case DateOnly d:
                writer.WriteStringValue(d.ToString("o"));
                return;
            case TimeOnly t:
                writer.WriteStringValue(t.ToString("o"));
                return;
            default: // Handle other primitive types, like strings, numbers, etc.
                if (typeCode is not TypeCode.Object)
                {
                    JsonSerializer.Serialize(writer, value, type);
                    return;
                }
                break;
        }

        // Handle cyclic references and unsupported types
        if (type.IsClass)
        {
            if (this._visited.Any(visited => Object.ReferenceEquals(visited, value)))
            {
                writer.WriteStringValue(string.Format(_fallbackMessageFormat, "cyclic references"));
                return;
            }
            this._visited.Push(value);
        }

        if (!this.TryWriteCollection(writer, value, options)) this.WriteProperties(writer, value, type, options);
        if (type.IsClass) this._visited.Pop();
    }

    private bool TryWriteCollection(Utf8JsonWriter writer, object? value, JsonSerializerOptions options)
    {
        if (value is IDictionary dictionary)
        {
            writer.WriteStartObject();
            foreach (DictionaryEntry entry in dictionary)
            {
                writer.WritePropertyName(entry.Key.ToString() ?? "");
                this.WriteItem(writer, entry.Value, options);
            }
            writer.WriteEndObject();
            return true;
        }

        if (value is IEnumerable enumerable and not string)
        {
            writer.WriteStartArray();
            foreach (var item in enumerable) this.WriteItem(writer, item, options);
            writer.WriteEndArray();
            return true;
        }

        return false;
    }

    private void WriteItem(Utf8JsonWriter writer, object? item, JsonSerializerOptions options)
    {
        var itemType = item?.GetType() ?? typeof(object);
        JsonSerializer.Serialize(writer, item, itemType, this.PrepareJsonSerializerOptions(options, itemType));
    }

    private void WriteProperties(Utf8JsonWriter writer, object value, Type type, JsonSerializerOptions options)
    {
        writer.WriteStartObject();

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0))
        {
            writer.WritePropertyName(property.Name);

            var propType = property.PropertyType;
            try
            {
                var propValue = property.GetValue(value);
                propType = propValue?.GetType() ?? propType;

                if (IsUnsupportedType(propType)) WriteUnsupported(writer, propType);
                else if (!this.TryWriteCollection(writer, propValue, options)) JsonSerializer.Serialize(writer, propValue, propType, this.PrepareJsonSerializerOptions(options, propType));
            }
            catch (Exception)
            {
                WriteUnsupported(writer, propType);
            }
        }

        writer.WriteEndObject();
    }

    private static void WriteUnsupported(Utf8JsonWriter writer, Type type)
    {
        writer.WriteStringValue(string.Format(_fallbackMessageFormat, $"type '{TypeUtility.GetTypeDisplayText(type).First()}'"));
    }
#pragma warning restore IL2026, IL2027, IL2067, IL2070, IL2072

    /// <summary>
    /// Returns a <see cref="JsonSerializerOptions"/> instance augmented with a <see cref="JsonFallbackConverter{T}"/> for the given value type if it is a plain object type.
    /// </summary>
    /// <param name="options">The base serializer options to extend.</param>
    /// <param name="valueType">The runtime type of the value being serialized.</param>
    private JsonSerializerOptions PrepareJsonSerializerOptions(JsonSerializerOptions options, Type valueType)
    {
        if (TypeUtility.IsPlainObjectType(valueType))
        {
#pragma warning disable IL2070, IL2071
            var jsonConverterType = typeof(JsonFallbackConverter<>).MakeGenericType(valueType);
#pragma warning restore IL2070, IL2071
            if (!options.Converters.Any(converter => converter.GetType().FullName == jsonConverterType.FullName))
            {
                var jsonSerializer = (JsonConverter?)Activator.CreateInstance(jsonConverterType, this._visited);
                options = new JsonSerializerOptions(options);
                options.Converters.Add(jsonSerializer!);
            }
        }
        return options;
    }

    /// <summary>
    /// Determines whether the specified type cannot be meaningfully serialized (e.g., delegates, expressions, or event callbacks).
    /// </summary>
    /// <param name="type">The type to test.</param>
    private static bool IsUnsupportedType(Type type)
    {
        return type == typeof(EventCallback) ||
                TypeUtility.GetOpenType(type) == typeof(EventCallback<>) ||
                typeof(Delegate).IsAssignableFrom(type) ||
                typeof(Expression).IsAssignableFrom(type);
    }
}
