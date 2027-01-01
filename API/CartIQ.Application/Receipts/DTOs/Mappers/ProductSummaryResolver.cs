using AutoMapper;
using CartIQ.Domain.Entities;
using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Receipts.DTOs.Mappers;

public class ProductSummaryResolver : IValueResolver<ReceiptItem, ReceiptItemDto, ProductSummaryDto?>
{
    public ProductSummaryDto? Resolve(
        ReceiptItem source,
        ReceiptItemDto destination,
        ProductSummaryDto? destMember,
        ResolutionContext context)
    {
        var product = source.Product;
        if (product is null)
            return null;

        return new ProductSummaryDto
        {
            Id = product.Id,
            Name = product.Name,
            Brand = product.Brands.FirstOrDefault(),
            Barcode = product.Barcode,
            HasNutritionData = product.HasNutritionData,
            Nutrition = product.HasNutritionData && product.Nutrition is not null
                ? MapNutrition(product.Nutrition)
                : null
        };
    }

    private static NutritionSummaryDto MapNutrition(NutritionFacts n) => new()
    {
        Kcal = n.EnergyKcalPer100g ?? (n.EnergyKjPer100g / 4.184),
        Protein = n.ProteinsPer100g,
        Carbs = n.CarbohydratesPer100g,
        Fat = n.FatPer100g,
        Sugars = n.SugarsPer100g,
        SaturatedFat = n.SaturatedFatPer100g,
        Salt = n.SaltPer100g
    };
}