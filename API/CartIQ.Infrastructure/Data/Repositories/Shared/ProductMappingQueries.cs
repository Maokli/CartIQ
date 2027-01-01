using CartIQ.Domain.Entities.Products;
using Microsoft.EntityFrameworkCore;

namespace CartIQ.Infrastructure.Data.Repositories.Shared;

public static class ProductMappingQueries
{
    public static IQueryable<Product> GetProductByName(this ApplicationDbContext dbContext, string productName)
    {
        return dbContext.Products
            .AsNoTracking()
            .Where(p => EF.Functions.Like(
                p.Name,
                $"%{EscapeLikePattern(productName)}%",
                "\\"));
    }
    
    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }
}