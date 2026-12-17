using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.ReceiptClassification.Interfaces;

public interface IProductsRetrieveService
{
    /// <summary>
    /// Orchestrates a search strategy either from local sources or third party app.
    /// </summary>
    /// <param name="productName">Inferred product name, e.g. "Nutella 400g". Blank input returns an empty list.</param>
    /// <param name="maxResults">Upper bound on candidates requested from the provider.</param>
    /// <returns>
    /// <see cref="Product"/> entities (no Id / audit values), de-duplicated by barcode, in the provider's
    /// </returns>
    Task<IReadOnlyList<Product>> RetrieveAsync(
        string productName,
        CancellationToken cancellationToken,
        int maxResults = 5);
}