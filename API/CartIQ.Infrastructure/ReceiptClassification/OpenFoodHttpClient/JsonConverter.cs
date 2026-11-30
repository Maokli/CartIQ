using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Models;

namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Converter;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// The OFF API is inconsistent: the same field can arrive as "500", 500, true or null.
/// This reads any scalar (or even an object/array, as raw JSON text) into a string.
/// </summary>
public sealed class FlexibleStringConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                return reader.GetString();
            case JsonTokenType.True:
                return "true";
            case JsonTokenType.False:
                return "false";
            default:
                using (var doc = JsonDocument.ParseValue(ref reader))
                    return doc.RootElement.GetRawText();
        }
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}

/// <summary>
/// Reads a JSON array into List&lt;string&gt;. Tolerates a single scalar instead of an array
/// and non-string elements (numbers, "{}" objects documented for some *_tags fields), which are kept as raw text.
/// </summary>
public sealed class FlexibleStringListConverter : JsonConverter<List<string>>
{
    private static string? ReadElement(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null: return null;
            case JsonTokenType.String: return reader.GetString();
            case JsonTokenType.True: return "true";
            case JsonTokenType.False: return "false";
            default:
                using (var doc = JsonDocument.ParseValue(ref reader))
                    return doc.RootElement.GetRawText();
        }
    }

    public override List<string>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        var result = new List<string>();

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            var single = ReadElement(ref reader);
            if (single is not null) result.Add(single);
            return result;
        }

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            var item = ReadElement(ref reader);
            if (item is not null) result.Add(item);
        }

        return result;
    }

    public override void Write(Utf8JsonWriter writer, List<string> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value) writer.WriteStringValue(item);
        writer.WriteEndArray();
    }
}


/// <summary>
/// Packaging shape/material/recycling are documented as { "id": "en:bottle", "lc_name": "bouteille" }
/// but the live API often sends just the string "en:bottle". Accepts both.
/// </summary>
public sealed class TaxonomyTagConverter : JsonConverter<TaxonomyTag>
{
    private static string? AsText(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.String => e.GetString(),
        _ => e.GetRawText(),
    };

    public override TaxonomyTag? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
            return new TaxonomyTag { ExternalId = AsText(root) };

        return new TaxonomyTag
        {
            ExternalId = root.TryGetProperty("id", out var id) ? AsText(id) : null,
            LcName = root.TryGetProperty("lc_name", out var name) ? AsText(name) : null,
        };
    }

    public override void Write(Utf8JsonWriter writer, TaxonomyTag value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        if (value.ExternalId is not null) writer.WriteString("id", value.ExternalId);
        if (value.LcName is not null) writer.WriteString("lc_name", value.LcName);
        writer.WriteEndObject();
    }
}
