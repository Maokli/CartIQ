namespace CartIQ.Application.Products.DTOs;


public class ProductDto
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Brand { get; set; }
    public string? Barcode { get; set; }
    public bool HasNutritionData { get; set; }
    public NutritionSummaryDto? Nutrition { get; set; }
}

// All values per 100 g
public class NutritionSummaryDto
{
    public double? Kcal { get; set; }
    public double? Protein { get; set; }
    public double? Carbs { get; set; }
    public double? Fat { get; set; }
    public double? Sugars { get; set; }
    public double? SaturatedFat { get; set; }
    public double? Salt { get; set; }
}