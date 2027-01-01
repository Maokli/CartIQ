using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Products.Interfaces;

public interface IProductsResolver
{
    public Task<IReadOnlyList<Product>> ResolveAsync(string productName, int pageIndex, int pageSize,
        CancellationToken cancellationToken);
}