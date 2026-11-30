namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;


/// <summary>
/// Open Food Facts is crowd-sourced and its published schema doesn't always match the live data
/// (a count sent as "", 12.0 instead of 12, [] instead of {} ...). System.Text.Json fails the whole
/// document on the first mismatch, so before deserializing this walks the JSON against the model types and:
///  * coerces what can be coerced ("12" -> 12, 12.0 -> 12, 12 -> 12.0),
///  * drops what can't (the property keeps its default value),
///  * records a warning for everything it dropped (except plain empty strings, which just mean "no value").
/// Unknown properties are left alone so they still end up in the ExtensionData bags.
/// </summary>
internal sealed class ResponseSanitizer
{
    private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> Maps = new();
    private readonly List<string> _warnings;

    private ResponseSanitizer(List<string> warnings) => _warnings = warnings;

    public static JsonNode Sanitize(JsonNode? root, Type rootType, List<string> warnings)
    {
        if (root is not JsonObject)
            throw new JsonException("Expected a JSON object at the root of the response.");

        var node = root;
        new ResponseSanitizer(warnings).Fix(ref node, rootType, "$");
        return node!;
    }

    private static bool IsModel(Type t) =>
        t.IsClass && t.Namespace == typeof(ResponseSanitizer).Namespace && t.GetCustomAttribute<JsonConverterAttribute>() is null;

    private static (bool isList, bool isDict, Type elem) Unwrap(Type t)
    {
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)) return (true, false, t.GetGenericArguments()[0]);
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>)) return (false, true, t.GetGenericArguments()[1]);
        return (false, false, t);
    }

    private static Dictionary<string, PropertyInfo> GetMap(Type t) => Maps.GetOrAdd(t, static type =>
    {
        var map = new Dictionary<string, PropertyInfo>();
        foreach (var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (p.GetCustomAttribute<JsonIgnoreAttribute>() is not null) continue;
            if (p.GetCustomAttribute<JsonExtensionDataAttribute>() is not null) continue;
            var name = p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
                       ?? JsonNamingPolicy.SnakeCaseLower.ConvertName(p.Name);
            map[name] = p;
        }
        return map;
    });

    private void Warn(string path, Type expected, JsonNode node, string? why = null)
    {
        var json = node.ToJsonString();
        if (json.Length > 40) json = json[..40] + "...";
        _warnings.Add($"{path}: dropped {json} (expected {expected.Name}{(why is null ? "" : ", " + why)})");
    }

    private static bool IsEmptyString(JsonNode node) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.String && string.IsNullOrWhiteSpace(v.GetValue<string>());

    /// <summary>Returns false when the value must be removed from its parent.</summary>
    private bool Fix(ref JsonNode? node, Type type, string path)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        var u = underlying ?? type;
        var (isList, isDict, elem) = Unwrap(u);

        if (node is null)
            // JSON null is fine for strings/nullables/objects; for non-nullable values and collections drop it so the default stays.
            return !(u.IsValueType && underlying is null) && !isList && !isDict;

        if (u == typeof(string) || u == typeof(JsonElement) || (isList && elem == typeof(string)))
            return true; // tolerant converters handle these

        if (u == typeof(int) || u == typeof(long) || u == typeof(double))
            return FixNumber(ref node, u, path);

        if (isList)
        {
            if (node is not JsonArray arr)
            {
                if (!IsEmptyString(node)) Warn(path, u, node);
                return false;
            }
            for (var i = arr.Count - 1; i >= 0; i--)
            {
                var child = arr[i];
                var before = child;
                if (!Fix(ref child, elem, $"{path}[{i}]")) arr.RemoveAt(i);
                else if (!ReferenceEquals(before, child)) arr[i] = child;
            }
            return true;
        }

        if (isDict)
        {
            if (node is not JsonObject obj)
            {
                if (!IsEmptyString(node)) Warn(path, u, node);
                return false;
            }
            foreach (var key in obj.Select(kv => kv.Key).ToList())
            {
                var child = obj[key];
                var before = child;
                if (!Fix(ref child, elem, $"{path}.{key}")) obj.Remove(key);
                else if (!ReferenceEquals(before, child)) obj[key] = child;
            }
            return true;
        }

        if (IsModel(u))
        {
            if (node is not JsonObject obj)
            {
                if (!IsEmptyString(node)) Warn(path, u, node);
                return false;
            }
            var map = GetMap(u);
            foreach (var key in obj.Select(kv => kv.Key).ToList())
            {
                if (!map.TryGetValue(key, out var prop)) continue; // unknown -> ExtensionData
                var child = obj[key];
                var before = child;
                if (!Fix(ref child, prop.PropertyType, $"{path}.{key}")) obj.Remove(key);
                else if (!ReferenceEquals(before, child)) obj[key] = child;
            }
            return true;
        }

        return true;
    }

    private bool FixNumber(ref JsonNode? node, Type u, string path)
    {
        var n = node!;
        var kind = n.GetValueKind();
        double d;

        if (kind == JsonValueKind.Number)
        {
            var el = n.GetValue<JsonElement>();
            if (u == typeof(long) && el.TryGetInt64(out _)) return true;
            if (u == typeof(int) && el.TryGetInt32(out _)) return true;
            if (u == typeof(double)) return true;
            d = el.GetDouble();
        }
        else if (kind == JsonValueKind.String)
        {
            var s = n.GetValue<string>();
            if (string.IsNullOrWhiteSpace(s)) return false; // "" = no value
            if (!double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
            {
                Warn(path, u, n, "not a number");
                return false;
            }
        }
        else
        {
            Warn(path, u, n);
            return false;
        }

        if (!double.IsFinite(d)) { Warn(path, u, n, "not finite"); return false; }

        if (u == typeof(double)) { node = JsonValue.Create(d); return true; }

        if (d != Math.Floor(d)) { Warn(path, u, n, "not a whole number, consider a double property"); return false; }

        var inRange = u == typeof(int)
            ? d >= int.MinValue && d <= int.MaxValue
            : d >= -9.2e18 && d <= 9.2e18;
        if (!inRange) { Warn(path, u, n, "out of range"); return false; }

        node = JsonValue.Create((long)d);
        return true;
    }
}
