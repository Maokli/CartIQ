using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CartIQ.Infrastructure.Data.Repositories;

public class ProductsRepository : IProductsRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ProductsRepository(ApplicationDbContext dbContext,  ILogger<ProductsRepository> logger)
    {
        _dbContext = dbContext;
    }
    
    public async Task<List<Product>> AddProductsAsync(List<Product> products, CancellationToken cancellationToken)
    {
        // 1. Dedup the incoming list by barcode (first occurrence wins)
        var uniqueProducts = products
            .GroupBy(p => p.Barcode)
            .ToDictionary(g => g.Key, g => g.First());

        // 2. Load existing products as a barcode -> Id lookup
        var barCodes = uniqueProducts.Keys.ToList();
        var existingIds = await _dbContext.Products
            .Where(p => barCodes.Contains(p.Barcode))
            .Select(p => new { p.Barcode, p.Id })
            .ToDictionaryAsync(p => p.Barcode, p => p.Id, cancellationToken);

        // 3. Insert only the ones that don't exist yet
        var now = DateTime.UtcNow;
        foreach (var (barcode, product) in uniqueProducts)
        {
            if (existingIds.ContainsKey(barcode))
                continue;

            product.CreatedBy = "louay";
            product.Created = now;
            product.LastModifiedBy = "louay";
            product.LastModified = now;

            _dbContext.Products.Add(product);
        }
        
        await _dbContext.SaveChangesAsync(cancellationToken);

        // 4. Map IDs back onto every input product (including duplicates)
        foreach (var product in products)
        {
            product.Id = existingIds.TryGetValue(product.Barcode, out var existingId)
                ? existingId
                : uniqueProducts[product.Barcode].Id; // populated by EF after SaveChanges
        }

        return products;
    }
    public async Task<List<Product>> GetProductsByNameAsync(
        string name,
        CancellationToken cancellationToken,
        int? maxResults = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return [];

        var normalizedName = StringUtils.Normalize(name);

        var query = _dbContext.Products
            .AsNoTracking()
            .Where(p => EF.Functions.Like(
                p.Name,
                $"%{EscapeLikePattern(normalizedName)}%",
                "\\"));

        if (maxResults.HasValue)
        {
            Guard.Against.NegativeOrZero(maxResults.Value, nameof(maxResults));
            query = query.Take(maxResults.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }
}