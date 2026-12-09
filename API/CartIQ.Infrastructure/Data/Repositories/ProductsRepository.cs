using CartIQ.Application.Common.Interfaces;
using CartIQ.Domain.Entities.Products;

namespace CartIQ.Infrastructure.Data.Repositories;

public class ProductsRepository : IProductsRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ProductsRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<List<Product>> AddProductsAsync(List<Product> products, CancellationToken cancellationToken)
    {
        // TODO: fix this mess
        foreach (var product in products)
        {
            product.CreatedBy = "louay";
            product.Created =  DateTime.UtcNow;
            product.LastModifiedBy = "louay";
            product.LastModified =  DateTime.UtcNow;
        
            _dbContext.Products.Add(product);
        }
        
        await  _dbContext.SaveChangesAsync(cancellationToken);
        
        return products;
    }
}