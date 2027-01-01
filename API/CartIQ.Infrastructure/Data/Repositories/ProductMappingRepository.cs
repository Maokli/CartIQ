using CartIQ.Application.Products.Commands.AddProductMappings;
using CartIQ.Application.Products.Interfaces;
using CartIQ.Domain.Entities.Products;
using Microsoft.EntityFrameworkCore;

namespace CartIQ.Infrastructure.Data.Repositories;

public class ProductMappingRepository : IProductMappingRepository
{
    private readonly ApplicationDbContext _dbContext;
    public ProductMappingRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<List<ProductMapping>> AddMappings(IReadOnlyList<AddProductMappingCommandDto> mappings, CancellationToken cancellationToken)
    {
        var mappingsToAdd = mappings.Select(dto => 
            new ProductMapping()
            {
                ProductName = dto.productName,
                ProductId = dto.productId,
                // TODO: fix ugly meess
                CreatedBy = "louay",
                Created =  DateTime.UtcNow,
                LastModifiedBy = "louay",
                LastModified =  DateTime.UtcNow,
            }
        ).ToList();
        
        _dbContext.ProductMappings.AddRange(mappingsToAdd);
        await _dbContext.SaveChangesAsync(cancellationToken);
        
        return mappingsToAdd;
    }
    
    public async Task<IReadOnlyList<ProductMapping>> GetByProductNamesAsync(
        IReadOnlyCollection<string> productNames,
        CancellationToken cancellationToken)
    {
        var mappings = await _dbContext.ProductMappings
            .AsNoTracking()
            .Include(x => x.Product)
            .Where(x => productNames.Contains(x.ProductName))
            .ToListAsync(cancellationToken);

        return mappings
            .GroupBy(x => x.ProductName)
            .Select(g => g
                .OrderByDescending(x => x.Created)
                .ThenByDescending(x => x.Id)
                .First())
            .ToList();
    }
}