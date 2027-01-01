using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.Products.Interfaces;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Domain.Entities.Products;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.Products.Implementations;

public class ProductsResolver : IProductsResolver
{
    private readonly IProductsRetrieveService _retrieveService;
    private readonly IProductsRepository _productsRepository;
    private readonly ILogger<ProductsResolver> _logger;

    public ProductsResolver(IProductsRetrieveService retrieveService,
        IProductsRepository productsRepository,
        ILogger<ProductsResolver> logger)
    {
        _retrieveService = retrieveService;
        _productsRepository = productsRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Product>> ResolveAsync(string productName, int pageIndex, int pageSize,
        CancellationToken cancellationToken)
    {
        var products = await _retrieveService.RetrieveAsync(productName, pageIndex, pageSize, cancellationToken);

        // Id == default means it came from OFF and isn't persisted yet
        var unsaved = products.Where(p => p.Id == default).ToList();
        if (unsaved.Count == 0)
            return products;

        // Guard against products that are already in the DB under a different name match
        var existing = await _productsRepository.GetProductsByBarcodesAsync(
            unsaved.Select(p => p.Barcode).Distinct().ToList(), cancellationToken);
        var existingByBarcode = existing.ToDictionary(p => p.Barcode, StringComparer.OrdinalIgnoreCase);

        var toAdd = unsaved
            .Where(p => !existingByBarcode.ContainsKey(p.Barcode))
            .DistinctBy(p => p.Barcode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (toAdd.Count > 0)
        {
            // Save must complete before returning so generated Ids are written back to these instances
            await _productsRepository.AddProductsAsync(toAdd, cancellationToken);
            _logger.LogInformation("Persisted {Count} new products", toAdd.Count);
        }

        // Swap in the already-persisted instance where we found one
        return products
            .Select(p => p.Id == default && existingByBarcode.TryGetValue(p.Barcode, out var saved) ? saved : p)
            .ToList();
    }
}