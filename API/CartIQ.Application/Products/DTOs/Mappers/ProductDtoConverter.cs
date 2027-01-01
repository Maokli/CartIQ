
using AutoMapper;
using CartIQ.Application.Common.Models;
using CartIQ.Domain.Entities;
using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Products.DTOs.Mappers;

public class ProductDtoConverter : ITypeConverter<Product, ProductDto>
{
    public ProductDto Convert(Product source, ProductDto destination, ResolutionContext context)
    {
        return new ProductDto
        {
            Id = source.Id,
            Name = source.Name,
            Brand = source.Brands.FirstOrDefault(),
            Barcode = source.Barcode,
            HasNutritionData = source.HasNutritionData,
            Nutrition = source.HasNutritionData && source.Nutrition is not null
                ? MapNutrition(source.Nutrition)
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