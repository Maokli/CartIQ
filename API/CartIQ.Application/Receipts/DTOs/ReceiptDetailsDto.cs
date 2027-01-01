namespace CartIQ.Application.Receipts.DTOs;

public class ReceiptItemDto
{
    public Guid Id { get; set; }
    public required string ProductName { get; set; }
    public double ProductPrice { get; set; }
    public ProductSummaryDto? Product { get; set; }
}

public class ProductSummaryDto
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

public class ReceiptDetailsDto
{
    public Guid Id { get; set; }
    public string Merchant { get; set; }
    public string Currency { get; set; }
    public IReadOnlyCollection<ReceiptItemDto> Items { get; set; }
}