using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.ReceiptClassification.Interfaces;

public interface IProductsRetrieveService
{
    /// <summary>
    /// Orchestrates a search strategy either from local sources or third party app.
    /// </summary>
    /// <param name="productName">Inferred product name, e.g. "Nutella 400g". Blank input returns an empty list.</param>
    /// <param name="pageIndex">Page number, starts from 1.</param>
    /// <param name="pageSize">Upper bound of elements to get.</param>
    /// <param name="cancellationToken">Used to track & cancel operation</param>
    /// <returns>
    /// <see cref="Product"/> entities (no Id / audit values), de-duplicated by barcode, in the provider's
    /// </returns>
    Task<IReadOnlyList<Product>> RetrieveAsync(
        string productName,
        int pageIndex,
        int pageSize,
        CancellationToken cancellationToken);
}