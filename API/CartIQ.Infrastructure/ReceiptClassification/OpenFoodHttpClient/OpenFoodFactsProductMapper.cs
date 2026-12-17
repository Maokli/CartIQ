using System.Globalization;
using System.Text.Json;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
// Aliases because both the OFF models and the domain have a "Product".
using OffNutriments = CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Models.Nutriments;
using OffProduct = CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Models.Product;

namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient;

/// <summary>
/// Anti-corruption layer: translates an Open Food Facts product into CartIQ's <see cref="Product"/>.
/// Translation only. It knows OFF's field names and conventions; it makes no business decisions.
/// </summary>
public sealed class OpenFoodFactsProductMapper
{
    public const string SourceName = "OpenFoodFacts";

    /// <summary>
    /// The OFF fields this mapper reads. The client sends them as the "fields" whitelist so OFF returns small
    /// payloads instead of full product documents. KEEP IN SYNC when the mapper starts reading another field.
    /// </summary>
    public static readonly IReadOnlyList<string> RequiredFields = new[]
    {
        "code", "product_name", "product_name_en", "generic_name", "abbreviated_product_name",
        "brands", "categories", "categories_tags", "pnns_groups_1", "pnns_groups_2",
        "nutriments", "no_nutrition_data", "nutrition_data_per",
    };

    /// <summary>Maps many hits: unusable ones (no barcode/name) are skipped, duplicate barcodes keep the first hit.</summary>
    public IReadOnlyList<Product> ToEntities(IEnumerable<OffProduct> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);

        var result = new List<Product>();
        var seenBarcodes = new HashSet<string>(StringComparer.Ordinal);

        foreach (var source in sources)
        {
            var entity = ToEntity(source);
            if (entity is not null && seenBarcodes.Add(entity.Barcode))
                result.Add(entity);
        }

        return result;
    }

    /// <returns>
    /// The mapped entity, or null when the OFF record can't identify a product (no barcode or no usable name).
    /// Audit fields and Id are left untouched (set by your DbContext / interceptor).
    /// </returns>
    public Product? ToEntity(OffProduct source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var barcode = source.Code?.Trim();
        var name = FirstNonEmpty(source.ProductName, source.ProductNameEn, source.GenericName, source.AbbreviatedProductName);
        name = StringUtils.Normalize(name);
        
        if (string.IsNullOrEmpty(barcode) || name is null)
            return null;

        var nutrition = MapNutrition(source.Nutriments);

        return new Product
        {
            Barcode = barcode,
            Name = name,
            Brands = SplitCsv(source.Brands),
            Categories = MapCategories(source),
            FoodGroup = FirstKnown(source.PnnsGroups1, source.PnnsGroups2) ?? "",
            Nutrition = nutrition,
            // OFF flags products whose contributors ticked "no nutrition data"; otherwise we need at least one value.
            HasNutritionData = !IsTrue(source.NoNutritionData) && HasAnyValue(nutrition),
            NutritionDataPer = NullIfEmpty(source.NutritionDataPer) ?? "",
            Source = SourceName,
        };
    }

    // ---- categories: language-neutral taxonomy tags ("en:hazelnut-spreads"); falls back to the free-text list ----
    private static List<string> MapCategories(OffProduct p)
    {
        var tags = p.CategoriesTags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return tags.Count > 0 ? tags : SplitCsv(p.Categories);
    }

    // ---- nutrition: always the "<nutrient>_100g" keys, which OFF normalises to 100 g / 100 ml ----
    private static NutritionFacts MapNutrition(OffNutriments? n) => new()
    {
        EnergyKcalPer100g = Per100g(n, "energy-kcal"),
        EnergyKjPer100g = Per100g(n, "energy-kj"),
        FatPer100g = Per100g(n, "fat"),
        SaturatedFatPer100g = Per100g(n, "saturated-fat"),
        CarbohydratesPer100g = Per100g(n, "carbohydrates"),
        SugarsPer100g = Per100g(n, "sugars"),
        ProteinsPer100g = Per100g(n, "proteins"),
        SaltPer100g = Per100g(n, "salt"),
        SodiumPer100g = Per100g(n, "sodium"),
    };

    private static bool HasAnyValue(NutritionFacts f) =>
        new[]
        {
            f.EnergyKcalPer100g, f.EnergyKjPer100g, f.FatPer100g, f.SaturatedFatPer100g, f.CarbohydratesPer100g,
            f.SugarsPer100g, f.ProteinsPer100g, f.SaltPer100g, f.SodiumPer100g,
        }.Any(v => v.HasValue);

    // The suffixed keys aren't typed properties on the OFF model (open-ended bag), so they live in ExtensionData.
    private static double? Per100g(OffNutriments? n, string nutrient)
    {
        if (n?.ExtensionData is null || !n.ExtensionData.TryGetValue(nutrient + "_100g", out var el))
            return null;

        return el.ValueKind switch
        {
            JsonValueKind.Number => el.TryGetDouble(out var d) ? d : null,
            JsonValueKind.String => double.TryParse(el.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : null,
            _ => null,
        };
    }

    // ---- small helpers ----
    private static string? FirstNonEmpty(params string?[] values) =>
        values.Select(v => v?.Trim()).FirstOrDefault(v => !string.IsNullOrEmpty(v));

    /// <summary>First non-empty value that isn't OFF's "unknown" placeholder.</summary>
    private static string? FirstKnown(params string?[] values) =>
        values.Select(v => v?.Trim())
              .FirstOrDefault(v => !string.IsNullOrEmpty(v) && !v.Equals("unknown", StringComparison.OrdinalIgnoreCase));

    private static string? NullIfEmpty(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

    private static List<string> SplitCsv(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? new List<string>()
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .Distinct(StringComparer.OrdinalIgnoreCase)
                   .ToList();

    private static bool IsTrue(string? v) =>
        v is not null && (v.Equals("on", StringComparison.OrdinalIgnoreCase)
                          || v.Equals("true", StringComparison.OrdinalIgnoreCase)
                          || v == "1" || v.Equals("yes", StringComparison.OrdinalIgnoreCase));
}
