using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Common.Interfaces;

public interface IProductsRepository
{
    public Task<List<Product>> AddProductsAsync(List<Product> products, CancellationToken cancellationToken);

    public Task<List<Product>> GetProductsByNameAsync(
        string name,
        CancellationToken cancellationToken,
        int? maxResults = null);
}