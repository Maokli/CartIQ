using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Common.Interfaces;

public interface IProductsRepository
{
    public Task<List<Product>> AddProductsAsync(List<Product> products, CancellationToken cancellationToken);

    public Task<List<Product>> GetProductsByNameAsync(
        string name,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken);

    Task<int> CountProductsByNameAsync(string name, CancellationToken cancellationToken);
    
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Checks if products with the given Ids exist in the db.
    /// </summary>
    /// <returns>The Ids that were not found in the DB.</returns>
    Task<List<Guid>> ExistsAsync(List<Guid> ids, CancellationToken cancellationToken);
    
    Task<List<Product>> GetProductsByBarcodesAsync(IReadOnlyCollection<string> barcodes, CancellationToken cancellationToken);
}