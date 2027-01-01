using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;
using CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Converter;

namespace CartIQ.Infrastructure.ReceiptClassification.OpenFoodHttpClient.Models;

// ============================================================================================
// Design rules (so the move to EF Core is mostly configuration, not rewriting):
//
//  * Plain mutable classes with get/set + parameterless constructors (EF materializes them that way).
//  * Every nested object collection is a List<T> initialised to [] (never null) with a surrogate
//    `int Id` marked [JsonIgnore] -> these become real tables (one-to-many).
//  * Single nested objects (NutrientLevels, Nutriments, EcoscoreData ...) have NO Id -> configure them as
//    OwnsOne(...) (table splitting) or OwnsOne(...).ToJson().
//  * The API's own "id" fields are mapped to `ExternalId` so they never collide with the EF key `Id`.
//  * Product.Code (barcode) is the natural primary key.
//  * JsonPropertyName is only used where the snake_case naming policy in OpenFoodFactsClient.JsonOptions
//    can't derive the name (digits, hyphens, camelCase keys).
//  * Everything scalar is nullable: OFF data is crowd-sourced and any field can be missing.
// ============================================================================================

/// <summary>Root of the search response.</summary>
public class ProductSearchResponse
{
    /// <summary>Total number of matching products.</summary>
    public long Count { get; set; }
    public int Page { get; set; }
    /// <summary>Number of products in THIS page (not the total number of pages).</summary>
    public int PageCount { get; set; }
    public int PageSize { get; set; }
    public int Skip { get; set; }
    public List<Product> Products { get; set; } = [];

    /// <summary>
    /// Values the API sent in a shape the model can't hold; they were dropped (the property keeps its default).
    /// Not part of the API response and not persisted.
    /// </summary>
    [JsonIgnore, NotMapped] public List<string> MappingWarnings { get; set; } = [];
}

public class Product
{
    // ----- identity / general ------------------------------------------------------------
    /// <summary>Barcode. Natural key.</summary>
    [Key] public string Code { get; set; } = default!;
    /// <summary>API field "id" (usually equal to Code).</summary>
    [JsonPropertyName("id")] public string? ExternalId { get; set; }
    public string? AbbreviatedProductName { get; set; }
    public List<string> CodesTags { get; set; } = [];
    public string? GenericName { get; set; }
    public string? Lc { get; set; }
    public string? Lang { get; set; }
    public int? NovaGroup { get; set; }
    public string? NovaGroups { get; set; }
    public string? Obsolete { get; set; }
    public string? ObsoleteSinceDate { get; set; }
    public string? ProductName { get; set; }
    public string? ProductNameEn { get; set; }
    public string? ProductQuantity { get; set; }
    public string? ProductQuantityUnit { get; set; }
    public string? Quantity { get; set; }
    public int? SchemaVersion { get; set; }

    // ----- misc scores / completeness ----------------------------------------------------
    public int? AdditivesN { get; set; }
    public string? Checked { get; set; }
    public int? Complete { get; set; }
    public double? Completeness { get; set; }
    public string? EcoscoreGrade { get; set; }
    public double? EcoscoreScore { get; set; }
    public string? FoodGroups { get; set; }
    public List<string> FoodGroupsTags { get; set; } = [];
    public NutrientLevels? NutrientLevels { get; set; }

    // ----- packaging ----------------------------------------------------------------------
    public string? PackagingText { get; set; }
    public List<Packaging> Packagings { get; set; } = [];
    public int? PackagingsComplete { get; set; }

    [JsonPropertyName("pnns_groups_1")] public string? PnnsGroups1 { get; set; }
    [JsonPropertyName("pnns_groups_1_tags")] public List<string> PnnsGroups1Tags { get; set; } = [];
    [JsonPropertyName("pnns_groups_2")] public string? PnnsGroups2 { get; set; }
    [JsonPropertyName("pnns_groups_2_tags")] public List<string> PnnsGroups2Tags { get; set; } = [];

    // ----- popularity / serving ------------------------------------------------------------
    public long? PopularityKey { get; set; }
    public List<string> PopularityTags { get; set; } = [];
    public int? ScansN { get; set; }
    public int? UniqueScansN { get; set; }
    public string? ServingQuantity { get; set; }
    public string? ServingQuantityUnit { get; set; }
    public string? ServingSize { get; set; }

    // ----- brands / categories / places / labels -------------------------------------------
    public string? Brands { get; set; }
    public List<string> BrandsHierarchy { get; set; } = [];
    public string? BrandsLc { get; set; }
    public List<string> BrandsTags { get; set; } = [];
    public string? Categories { get; set; }
    public List<string> CategoriesHierarchy { get; set; } = [];
    public string? CategoriesLc { get; set; }
    public List<string> CategoriesTags { get; set; } = [];
    public List<string> CheckersTags { get; set; } = [];
    public string? Cities { get; set; }
    public List<string> CitiesTags { get; set; } = [];
    public List<string> CorrectorsTags { get; set; } = [];
    public string? Countries { get; set; }
    public List<string> CountriesHierarchy { get; set; } = [];
    public string? CountriesLc { get; set; }
    public List<string> CountriesTags { get; set; } = [];
    public List<string> EcoscoreTags { get; set; } = [];
    public string? EmbCodes { get; set; }
    public string? EmbCodesOrig { get; set; }
    public List<string> EmbCodesTags { get; set; } = [];
    public string? Labels { get; set; }
    public List<string> LabelsHierarchy { get; set; } = [];
    public string? LabelsLc { get; set; }
    public List<string> LabelsTags { get; set; } = [];
    public List<string> EntryDatesTags { get; set; } = [];
    public string? ManufacturingPlaces { get; set; }
    public List<string> ManufacturingPlacesTags { get; set; } = [];
    public List<string> NovaGroupsTags { get; set; } = [];
    public List<string> NutrientLevelsTags { get; set; } = [];

    // ----- images ----------------------------------------------------------------------------
    /// <summary>Keys: "front_en", "nutrition_fr", "1", "2" ... (selected images and raw uploads share this dictionary).</summary>
    public Dictionary<string, ProductImage> Images { get; set; } = new();
    public List<string> LastImageDatesTags { get; set; } = [];
    public long? LastImageT { get; set; }
    /// <summary>Keys: "front", "ingredients", "nutrition", "packaging".</summary>
    public Dictionary<string, SelectedImage> SelectedImages { get; set; } = new();
    public string? ImageSmallUrl { get; set; }
    public string? ImageThumbUrl { get; set; }
    public string? ImageUrl { get; set; }

    // ----- eco-score ---------------------------------------------------------------------------
    public EcoscoreData? EcoscoreData { get; set; }
    public string? EcoscoreExtendedDataVersion { get; set; }
    public string? EnvironmentImpactLevel { get; set; }
    public List<string> EnvironmentImpactLevelTags { get; set; } = [];

    // ----- additives / allergens ---------------------------------------------------------------
    public List<string> AdditivesTags { get; set; } = [];
    public string? Allergens { get; set; }
    public string? AllergensLc { get; set; }
    public List<string> AllergensHierarchy { get; set; } = [];
    public List<string> AllergensTags { get; set; } = [];

    // ----- ingredients -------------------------------------------------------------------------
    public List<Ingredient> Ingredients { get; set; } = [];
    /// <summary>Keys like "en:palm-oil", "en:vegan-status-unknown".</summary>
    public Dictionary<string, List<string>> IngredientsAnalysis { get; set; } = new();
    public List<string> IngredientsAnalysisTags { get; set; } = [];
    public int? IngredientsFromOrThatMayBeFromPalmOilN { get; set; }
    public int? IngredientsFromPalmOilN { get; set; }
    public List<string> IngredientsFromPalmOilTags { get; set; } = [];
    public List<string> IngredientsHierarchy { get; set; } = [];
    public int? IngredientsN { get; set; }
    public List<string> IngredientsNTags { get; set; } = [];
    public List<string> IngredientsOriginalTags { get; set; } = [];
    public double? IngredientsPercentAnalysis { get; set; }
    public int? IngredientsSweetenersN { get; set; }
    public int? IngredientsNonNutritiveSweetenersN { get; set; }
    public List<string> IngredientsTags { get; set; } = [];
    public string? IngredientsLc { get; set; }
    public string? IngredientsText { get; set; }
    public string? IngredientsTextWithAllergens { get; set; }
    public int? IngredientsThatMayBeFromPalmOilN { get; set; }
    public List<string> IngredientsThatMayBeFromPalmOilTags { get; set; } = [];
    public int? IngredientsWithSpecifiedPercentN { get; set; }
    public double? IngredientsWithSpecifiedPercentSum { get; set; }
    public int? IngredientsWithUnspecifiedPercentN { get; set; }
    public double? IngredientsWithUnspecifiedPercentSum { get; set; }
    public int? KnownIngredientsN { get; set; }
    public string? Origins { get; set; }
    public List<string> OriginsHierarchy { get; set; } = [];
    public string? OriginsLc { get; set; }
    public List<string> OriginsTags { get; set; } = [];
    public string? Traces { get; set; }
    public List<string> TracesHierarchy { get; set; } = [];
    public string? TracesLc { get; set; }
    public List<string> TracesTags { get; set; } = [];
    public int? UnknownIngredientsN { get; set; }

    // ----- nutrition ---------------------------------------------------------------------------
    public string? NoNutritionData { get; set; }
    public string? NutritionDataPer { get; set; }
    public string? NutritionDataPreparedPer { get; set; }
    public Nutriments? Nutriments { get; set; }
    public NutriscoreData? NutriscoreData { get; set; }
    public string? NutritionGradeFr { get; set; }
    public string? NutritionGrades { get; set; }
    public List<string> NutritionGradesTags { get; set; } = [];
    public int? NutritionScoreBeverage { get; set; }
    public int? NutritionScoreWarningFruitsVegetablesNutsEstimateFromIngredients { get; set; }
    public double? NutritionScoreWarningFruitsVegetablesNutsEstimateFromIngredientsValue { get; set; }
    public int? NutritionScoreWarningNoFiber { get; set; }
    public List<string> OtherNutritionalSubstancesTags { get; set; } = [];
    public List<string> UnknownNutrientsTags { get; set; } = [];
    public List<string> VitaminsTags { get; set; } = [];
    /// <summary>Keyed by Nutri-Score version: "2021", "2023".</summary>
    public Dictionary<string, NutriscoreVersion> Nutriscore { get; set; } = new();
    [JsonPropertyName("nutriscore_2021_tags")] public List<string> Nutriscore2021Tags { get; set; } = [];
    [JsonPropertyName("nutriscore_2023_tags")] public List<string> Nutriscore2023Tags { get; set; } = [];
    public string? NutriscoreGrade { get; set; }
    public int? NutriscoreScore { get; set; }
    public int? NutriscoreScoreOpposite { get; set; }
    public List<string> NutriscoreTags { get; set; } = [];
    /// <summary>API field "nutriscore_version" (renamed to avoid clashing with the NutriscoreVersion class).</summary>
    [JsonPropertyName("nutriscore_version")] public string? NutriscoreVersionName { get; set; }

    // ----- data quality / provenance -------------------------------------------------------------
    public List<string> DataQualityBugsTags { get; set; } = [];
    public List<string> DataQualityErrorsTags { get; set; } = [];
    public List<string> DataQualityInfoTags { get; set; } = [];
    public List<string> DataQualityTags { get; set; } = [];
    public List<string> DataQualityWarningsTags { get; set; } = [];
    public string? DataSources { get; set; }
    public List<string> DataSourcesTags { get; set; } = [];
    public List<string> LastCheckDatesTags { get; set; } = [];
    public long? LastCheckedT { get; set; }
    public string? LastChecker { get; set; }
    public string? States { get; set; }
    public List<string> StatesHierarchy { get; set; } = [];
    public List<string> StatesTags { get; set; } = [];
    public List<string> MiscTags { get; set; } = [];
    public List<string> AdditivesOriginalTags { get; set; } = [];
    public List<string> AdditivesPrevOriginalTags { get; set; } = [];
    public List<string> AddedCountriesTags { get; set; } = [];
    public string? AllergensFromIngredients { get; set; }
    public string? AllergensFromUser { get; set; }
    public List<string> AminoAcidsPrevTags { get; set; } = [];
    public List<string> AminoAcidsTags { get; set; } = [];
    public double? CarbonFootprintPercentOfKnownIngredients { get; set; }
    /// <summary>Keys like "agribalyse_food_code:en", "ciqual_food_code:en".</summary>
    public Dictionary<string, string?> CategoriesProperties { get; set; } = new();
    public List<string> CategoriesPropertiesTags { get; set; } = [];
    public Dictionary<string, string?> CategoryProperties { get; set; } = new();
    public List<string> CiqualFoodNameTags { get; set; } = [];
    public string? ComparedToCategory { get; set; }
    public string? ConservationConditions { get; set; }
    public string? CustomerService { get; set; }
    public string? ExpirationDate { get; set; }
    public string? Link { get; set; }
    public List<string> MainCountriesTags { get; set; } = [];
    public List<string> MineralsPrevTags { get; set; } = [];
    public List<string> MineralsTags { get; set; } = [];
    public Dictionary<string, long?> OwnerFields { get; set; } = new();
    public Dictionary<string, List<List<string>>> NovaGroupsMarkers { get; set; } = new();
    public List<string> NucleotidesTags { get; set; } = [];
    public string? Origin { get; set; }
    public string? PurchasePlaces { get; set; }
    public List<string> PurchasePlacesTags { get; set; } = [];
    public string? Stores { get; set; }
    public List<string> StoresTags { get; set; } = [];
    public string? TracesFromIngredients { get; set; }
    public string? TracesFromUser { get; set; }
    public long? CreatedT { get; set; }
    public string? Creator { get; set; }
    public List<string> EditorsTags { get; set; } = [];
    public List<string> InformersTags { get; set; } = [];
    public string? InterfaceVersionCreated { get; set; }
    public string? InterfaceVersionModified { get; set; }
    /// <summary>Keys like "en:french" -> count.</summary>
    public Dictionary<string, double?> Languages { get; set; } = new();
    public Dictionary<string, double?> LanguagesCodes { get; set; } = new();
    public List<string> LanguagesHierarchy { get; set; } = [];
    public List<string> LanguagesTags { get; set; } = [];
    public List<string> LastEditDatesTags { get; set; } = [];
    public string? LastEditor { get; set; }
    public string? LastModifiedBy { get; set; }
    public long? LastModifiedT { get; set; }
    public long? LastUpdatedT { get; set; }
    public string? Owner { get; set; }
    public string? OwnersTags { get; set; }
    public List<string> PhotographersTags { get; set; } = [];
    public int? Rev { get; set; }
    public List<ProductSource> Sources { get; set; } = [];
    public SourcesFields? SourcesFields { get; set; }
    public string? Teams { get; set; }
    public List<string> TeamsTags { get; set; } = [];
    public string? UpdateKey { get; set; }
    /// <summary>Only filled when requested through fields=knowledge_panels. Shape is deeply dynamic, so kept as raw JSON.</summary>
    public Dictionary<string, JsonElement> KnowledgePanels { get; set; } = new();
    public List<AttributeGroup> AttributeGroups { get; set; } = [];

    /// <summary>
    /// Everything the API sends that is not modelled above (it is far richer than its published schema:
    /// ingredients_text_fr, product_name_de, _keywords, ...). Keeps the mapping lossless.
    /// Not mapped by EF; map to a JSON column (value converter) if you want to persist it.
    /// </summary>
    [JsonExtensionData, NotMapped]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}

// --------------------------------------------------------------------------------------------
// Small owned objects
// --------------------------------------------------------------------------------------------

public class NutrientLevels
{
    public string? Fat { get; set; }
    public string? Salt { get; set; }
    [JsonPropertyName("saturated-fat")] public string? SaturatedFat { get; set; }
    public string? Sugars { get; set; }
}

/// <summary>{ "id": "en:bottle", "lc_name": "bouteille" } (or just "en:bottle") - owned type, reused by Packaging.Shape/Material/Recycling.</summary>
[JsonConverter(typeof(TaxonomyTagConverter))]
public class TaxonomyTag
{
    [JsonPropertyName("id")] public string? ExternalId { get; set; }
    public string? LcName { get; set; }
}

public class Packaging
{
    [JsonIgnore] public int Id { get; set; }
    public int? NumberOfUnits { get; set; }
    public TaxonomyTag? Shape { get; set; }
    public TaxonomyTag? Material { get; set; }
    public TaxonomyTag? Recycling { get; set; }
    public string? QuantityPerUnit { get; set; }
    public double? QuantityPerUnitValue { get; set; }
    public string? QuantityPerUnitUnit { get; set; }
    public double? WeightSpecified { get; set; }
    public double? WeightMeasured { get; set; }
    public double? WeightEstimated { get; set; }
    public double? Weight { get; set; }
    public string? WeightSourceId { get; set; }
}

// --------------------------------------------------------------------------------------------
// Images
// --------------------------------------------------------------------------------------------

/// <summary>Union of the two shapes found in "images": selected images (rev/geometry/sizes) and raw uploads (sizes/uploaded_t/uploader).</summary>
public class ProductImage
{
    public int? Angle { get; set; }
    public string? CoordinatesImageSize { get; set; }
    public string? Geometry { get; set; }
    public string? Imgid { get; set; }
    public string? Normalize { get; set; }
    public string? Rev { get; set; }
    /// <summary>Keys: "100", "200", "400", "full".</summary>
    public Dictionary<string, ImageSize> Sizes { get; set; } = new();
    public string? WhiteMagic { get; set; }
    [JsonPropertyName("x1")] public string? X1 { get; set; }
    [JsonPropertyName("x2")] public string? X2 { get; set; }
    [JsonPropertyName("y1")] public string? Y1 { get; set; }
    [JsonPropertyName("y2")] public string? Y2 { get; set; }
    public long? UploadedT { get; set; }
    public string? Uploader { get; set; }
}

public class ImageSize
{
    public int? H { get; set; }
    public int? W { get; set; }
}

/// <summary>Language code -> image URL, for each rendition.</summary>
public class SelectedImage
{
    public Dictionary<string, string?> Display { get; set; } = new();
    public Dictionary<string, string?> Small { get; set; } = new();
    public Dictionary<string, string?> Thumb { get; set; } = new();
}

// --------------------------------------------------------------------------------------------
// Ingredients
// --------------------------------------------------------------------------------------------

public class Ingredient
{
    [JsonIgnore] public int Id { get; set; }
    [JsonPropertyName("id")] public string? ExternalId { get; set; }
    /// <summary>Sub-ingredients (recursive).</summary>
    public List<Ingredient> Ingredients { get; set; } = [];
    public double? Percent { get; set; }
    public double? PercentEstimate { get; set; }
    public double? PercentMax { get; set; }
    public double? PercentMin { get; set; }
    public string? Text { get; set; }
    public string? Vegan { get; set; }
    public string? Vegetarian { get; set; }
}

// --------------------------------------------------------------------------------------------
// Nutrition
// --------------------------------------------------------------------------------------------

/// <summary>
/// The API's nutriments object is open-ended: for every nutrient it holds fat, fat_100g, fat_serving,
/// fat_value, fat_unit, fat_prepared_100g ... The documented keys are typed below; all the others
/// (the *_100g / *_serving / *_unit variants) land in <see cref="ExtensionData"/>.
/// For EF, either keep this as a JSON column or normalise ExtensionData into (Name, Per100g, PerServing, Unit) rows.
/// </summary>
public class Nutriments
{
    public double? Alcohol { get; set; }
    public double? Carbohydrates { get; set; }
    [JsonPropertyName("carbohydrates-total")] public double? CarbohydratesTotal { get; set; }
    public double? Energy { get; set; }
    public double? EnergyValue { get; set; }
    public string? EnergyUnit { get; set; }
    [JsonPropertyName("energy-kcal")] public double? EnergyKcal { get; set; }
    [JsonPropertyName("energy-kj")] public double? EnergyKj { get; set; }
    public double? Fat { get; set; }
    [JsonPropertyName("fruits-vegetables-legumes-estimate-from-ingredients")] public double? FruitsVegetablesLegumesEstimateFromIngredients { get; set; }
    [JsonPropertyName("fruits-vegetables-nuts-estimate-from-ingredients")] public double? FruitsVegetablesNutsEstimateFromIngredients { get; set; }
    [JsonPropertyName("nova-group")] public double? NovaGroup { get; set; }
    [JsonPropertyName("nutrition-score-fr")] public double? NutritionScoreFr { get; set; }
    public double? Proteins { get; set; }
    public double? Salt { get; set; }
    [JsonPropertyName("saturated-fat")] public double? SaturatedFat { get; set; }
    public double? Sodium { get; set; }
    public double? Sugars { get; set; }
    [JsonPropertyName("carbon-footprint-from-known-ingredients_product")] public double? CarbonFootprintFromKnownIngredientsProduct { get; set; }
    [JsonPropertyName("carbon-footprint-from-known-ingredients_serving")] public double? CarbonFootprintFromKnownIngredientsServing { get; set; }
    public double? Erythritol { get; set; }

    [JsonExtensionData, NotMapped]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}

/// <summary>
/// Used both for "nutriscore_data" (legacy 2021 shape) and "nutriscore.{year}.data" (2021 and 2023 shapes):
/// it is the union of all those fields.
/// </summary>
public class NutriscoreData
{
    // 2021 / legacy
    public double? SaturatedFatRatio { get; set; }
    public double? SaturatedFatRatioPoints { get; set; }
    public double? SaturatedFatRatioValue { get; set; }
    public int? IsBeverage { get; set; }
    public int? IsCheese { get; set; }
    public int? IsWater { get; set; }
    public int? IsFat { get; set; }
    public double? Energy { get; set; }
    public double? EnergyPoints { get; set; }
    public double? EnergyValue { get; set; }
    public double? Fiber { get; set; }
    public double? FiberPoints { get; set; }
    public double? FiberValue { get; set; }
    public double? FruitsVegetablesNutsColzaWalnutOliveOils { get; set; }
    public double? FruitsVegetablesNutsColzaWalnutOliveOilsPoints { get; set; }
    public double? FruitsVegetablesNutsColzaWalnutOliveOilsValue { get; set; }
    public double? Proteins { get; set; }
    public double? ProteinsPoints { get; set; }
    public double? ProteinsValue { get; set; }
    public double? SaturatedFat { get; set; }
    public double? SaturatedFatPoints { get; set; }
    public double? SaturatedFatValue { get; set; }
    public double? Sodium { get; set; }
    public double? SodiumPoints { get; set; }
    public double? SodiumValue { get; set; }
    public double? Sugars { get; set; }
    public double? SugarsPoints { get; set; }
    public double? SugarsValue { get; set; }
    public double? NegativePoints { get; set; }
    public double? PositivePoints { get; set; }
    public string? Grade { get; set; }
    public double? Score { get; set; }

    // 2023
    public int? IsFatOilNutsSeeds { get; set; }
    public int? IsRedMeatProduct { get; set; }
    public NutriscoreComponents? Components { get; set; }
    public int? CountProteins { get; set; }
    public string? CountProteinsReason { get; set; }
    public double? NegativePointsMax { get; set; }
    public double? PositivePointsMax { get; set; }
    public List<string> PositiveNutrients { get; set; } = [];
}

public class NutriscoreComponents
{
    public List<NutriscoreComponent> Negative { get; set; } = [];
    public List<NutriscoreComponent> Positive { get; set; } = [];
}

public class NutriscoreComponent
{
    [JsonIgnore] public int Id { get; set; }
    [JsonPropertyName("id")] public string? ExternalId { get; set; }
    public double? Points { get; set; }
    public double? PointsMax { get; set; }
    public string? Unit { get; set; }
    public double? Value { get; set; }
}

public class NutriscoreVersion
{
    public int? CategoryAvailable { get; set; }
    public string? Grade { get; set; }
    public int? NutrientsAvailable { get; set; }
    public int? NutriscoreApplicable { get; set; }
    public int? NutriscoreComputed { get; set; }
    public double? Score { get; set; }
    public NutriscoreData? Data { get; set; }
}

// --------------------------------------------------------------------------------------------
// Eco-score
// --------------------------------------------------------------------------------------------

public class EcoscoreData
{
    public EcoscoreAdjustments? Adjustments { get; set; }
    public Agribalyse? Agribalyse { get; set; }
    public string? Grade { get; set; }
    /// <summary>Country code -> grade.</summary>
    public Dictionary<string, string?> Grades { get; set; } = new();
    public EcoscoreMissing? Missing { get; set; }
    public int? MissingDataWarning { get; set; }
    public EcoscorePreviousData? PreviousData { get; set; }
    public double? Score { get; set; }
    /// <summary>Country code -> score.</summary>
    public Dictionary<string, double?> Scores { get; set; } = new();
    public string? Status { get; set; }
}

public class EcoscoreAdjustments
{
    public OriginsOfIngredients? OriginsOfIngredients { get; set; }
    public EcoscorePackaging? Packaging { get; set; }
    public ProductionSystem? ProductionSystem { get; set; }
    public ThreatenedSpecies? ThreatenedSpecies { get; set; }
}

public class OriginsOfIngredients
{
    public List<AggregatedOrigin> AggregatedOrigins { get; set; } = [];
    public double? EpiScore { get; set; }
    public double? EpiValue { get; set; }
    public List<string> OriginsFromCategories { get; set; } = [];
    public List<string> OriginsFromOriginsField { get; set; } = [];
    public double? TransportationScore { get; set; }
    public Dictionary<string, double?> TransportationScores { get; set; } = new();
    public double? TransportationValue { get; set; }
    public Dictionary<string, double?> TransportationValues { get; set; } = new();
    public double? Value { get; set; }
    public Dictionary<string, double?> Values { get; set; } = new();
    public string? Warning { get; set; }
}

public class AggregatedOrigin
{
    [JsonIgnore] public int Id { get; set; }
    public string? EpiScore { get; set; }
    public string? Origin { get; set; }
    public double? Percent { get; set; }
    public double? TransportationScore { get; set; }
}

public class EcoscorePackaging
{
    public int? NonRecyclableAndNonBiodegradableMaterials { get; set; }
    public List<EcoscorePackagingItem> Packagings { get; set; } = [];
    public double? Score { get; set; }
    public double? Value { get; set; }
    public string? Warning { get; set; }
}

public class EcoscorePackagingItem
{
    [JsonIgnore] public int Id { get; set; }
    public double? EcoscoreMaterialScore { get; set; }
    public double? EcoscoreShapeRatio { get; set; }
    public string? Material { get; set; }
    public string? Shape { get; set; }
    public int? NumberOfUnits { get; set; }
    public string? QuantityPerUnit { get; set; }
    public string? QuantityPerUnitUnit { get; set; }
    public double? QuantityPerUnitValue { get; set; }
    public string? Recycling { get; set; }
    public double? WeightMeasured { get; set; }
}

public class ProductionSystem
{
    /// <summary>Documented as a string, sometimes sent as an array: both end up as a list.</summary>
    public List<string> Labels { get; set; } = [];
    public double? Value { get; set; }
    public string? Warning { get; set; }
}

public class ThreatenedSpecies
{
    public string? Ingredient { get; set; }
    public double? Value { get; set; }
}

public class Agribalyse
{
    public string? AgribalyseProxyFoodCode { get; set; }
    public string? AgribalyseFoodCode { get; set; }
    [JsonPropertyName("co2_agriculture")] public double? Co2Agriculture { get; set; }
    [JsonPropertyName("co2_consumption")] public double? Co2Consumption { get; set; }
    [JsonPropertyName("co2_distribution")] public double? Co2Distribution { get; set; }
    [JsonPropertyName("co2_packaging")] public double? Co2Packaging { get; set; }
    [JsonPropertyName("co2_processing")] public double? Co2Processing { get; set; }
    [JsonPropertyName("co2_total")] public double? Co2Total { get; set; }
    [JsonPropertyName("co2_transportation")] public double? Co2Transportation { get; set; }
    public string? Code { get; set; }
    public string? Dqr { get; set; }
    public double? EfAgriculture { get; set; }
    public double? EfConsumption { get; set; }
    public double? EfDistribution { get; set; }
    public double? EfPackaging { get; set; }
    public double? EfProcessing { get; set; }
    public double? EfTotal { get; set; }
    public double? EfTransportation { get; set; }
    public int? IsBeverage { get; set; }
    public string? NameEn { get; set; }
    public double? Score { get; set; }
    public string? Version { get; set; }
}

public class EcoscoreMissing
{
    public int? Labels { get; set; }
    public int? Origins { get; set; }
    public int? Packagings { get; set; }
}

public class EcoscorePreviousData
{
    public string? Grade { get; set; }
    public double? Score { get; set; }
    public Agribalyse? Agribalyse { get; set; }
}

// --------------------------------------------------------------------------------------------
// Provenance / attributes
// --------------------------------------------------------------------------------------------

public class ProductSource
{
    [JsonIgnore] public int Id { get; set; }
    [JsonPropertyName("id")] public string? ExternalId { get; set; }
    public List<string> Fields { get; set; } = [];
    /// <summary>Documented as "[{}]": kept as raw JSON. Not mappable by EF directly (use a value converter or [NotMapped]).</summary>
    public List<JsonElement> Images { get; set; } = [];
    public long? ImportT { get; set; }
    public string? Manufacturer { get; set; }
    public string? Name { get; set; }
    public string? SourceLicence { get; set; }
    public string? SourceLicenceUrl { get; set; }
    public string? Url { get; set; }
}

public class SourcesFields
{
    [JsonPropertyName("org-gs1")] public Gs1SourceFields? OrgGs1 { get; set; }
}

public class Gs1SourceFields
{
    [JsonPropertyName("gln")] public string? Gln { get; set; }
    [JsonPropertyName("gpcCategoryCode")] public string? GpcCategoryCode { get; set; }
    [JsonPropertyName("gpcCategoryName")] public string? GpcCategoryName { get; set; }
    [JsonPropertyName("isAllergenRelevantDataProvided")] public string? IsAllergenRelevantDataProvided { get; set; }
    [JsonPropertyName("lastChangeDateTime")] public string? LastChangeDateTime { get; set; }
    [JsonPropertyName("partyName")] public string? PartyName { get; set; }
    [JsonPropertyName("productionVariantDescription")] public string? ProductionVariantDescription { get; set; }
    [JsonPropertyName("publicationDateTime")] public string? PublicationDateTime { get; set; }
}

/// <summary>
/// Only present when requested via fields=attribute_groups. The published schema lists the attribute
/// fields directly on the group, while the live API nests them under "attributes";
/// both are modelled, so nothing is lost either way.
/// </summary>
public class AttributeGroup
{
    [JsonIgnore] public int Id { get; set; }
    [JsonPropertyName("id")] public string? ExternalId { get; set; }
    public string? Status { get; set; }
    public string? Title { get; set; }
    public double? Match { get; set; }
    public string? Grade { get; set; }
    public string? Name { get; set; }
    public string? IconUrl { get; set; }
    public string? Description { get; set; }
    public string? DescriptionShort { get; set; }
    /// <summary>Individual attributes (same shape as the group's own fields).</summary>
    public List<AttributeGroup> Attributes { get; set; } = [];
}
