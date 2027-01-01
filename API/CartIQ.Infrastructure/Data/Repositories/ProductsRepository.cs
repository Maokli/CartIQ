using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
using CartIQ.Infrastructure.Data.Repositories.Shared;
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
    public async Task<List<Product>> GetProductsByNameAsync(string name,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken)
    {
        Guard.Against.NegativeOrZero(pageSize);
        Guard.Against.NegativeOrZero(pageIndex);
        if (string.IsNullOrWhiteSpace(name))
            return [];

        var normalizedName = StringUtils.Normalize(name);

        var query = _dbContext.GetProductByName(normalizedName);
        
        var elementsToSkip = pageSize * (pageIndex - 1);
        query = query.Skip(elementsToSkip).Take(pageSize);
        
        return await query.ToListAsync(cancellationToken);
    }
    
    public async Task<int> CountProductsByNameAsync(string name, CancellationToken cancellationToken)
    {
        var normalizedName = StringUtils.Normalize(name);

        var query = _dbContext.GetProductByName(normalizedName);
        
        return await query.CountAsync(cancellationToken);
    }
    
    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Products
            .AsNoTracking()
            .AnyAsync(product => product.Id == id, cancellationToken);
    }
    
    public async Task<List<Guid>> ExistsAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        var existingIds = await _dbContext.Products
            .Where(product => ids.Contains(product.Id))
            .Select(product => product.Id)
            .ToListAsync(cancellationToken);

        return ids.Except(existingIds).ToList();
    }

    public async Task<List<Product>> GetProductsByBarcodesAsync(
        IReadOnlyCollection<string> barcodes, CancellationToken cancellationToken)
    {
        if (barcodes.Count == 0)
            return new List<Product>();

        return await _dbContext.Products
            .Where(product => barcodes.Contains(product.Barcode))
            .ToListAsync(cancellationToken);
    }
}