using CartIQ.Application.Common.Interfaces;
using CartIQ.Domain.Entities.Products;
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
}