using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.ReceiptClassification.Interfaces;

/// <summary>
/// Turns a product name (already inferred from receipt text by an earlier step) into candidate catalog products
/// carrying real data (barcode, brands, categories, nutrition). It does NOT classify and it does NOT persist:
/// that is up to the caller.
/// </summary>
public interface IProductEnricher
{
    /// <param name="productName">Inferred product name, e.g. "Nutella 400g". Blank input returns an empty list.</param>
    /// <param name="maxResults">Upper bound on candidates requested from the provider.</param>
    /// <returns>
    /// Unsaved <see cref="Product"/> entities (no Id / audit values), de-duplicated by barcode, in the provider's
    /// relevance order. Empty when nothing matches. Provider outages surface as exceptions (e.g. HttpRequestException).
    /// </returns>
    Task<IReadOnlyList<Product>> EnrichAsync(
        string productName,
        int maxResults = 5,
        CancellationToken cancellationToken = default);
}