using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.ReceiptClassification.Interfaces;

/// <summary>
/// Fetches products from a third party service.
/// </summary>
public interface IProductsSearchClient
{
    Task<IReadOnlyList<Product>> SearchAsync(
        string productName,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken);
}