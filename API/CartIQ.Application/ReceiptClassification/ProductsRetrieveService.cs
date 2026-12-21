using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.ReceiptClassification;

public class ProductsRetrieveService : IProductsRetrieveService
{
    private readonly IProductsSearchClient _productsSearchClient;
    private readonly IProductsRepository _productsRepository;
    private readonly ILogger<ProductsRetrieveService> _logger;

    public ProductsRetrieveService(IProductsSearchClient productsSearchClient,
        IProductsRepository productsRepository,
        ILogger<ProductsRetrieveService> logger)
    {
        _productsSearchClient = productsSearchClient;
        _productsRepository = productsRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Product>> RetrieveAsync(string productName,
        int pageIndex,   // 1-based, same as OFF
        int pageSize,
        CancellationToken cancellationToken)
    {
        productName = StringUtils.Normalize(productName);

        var dbTotal = await _productsRepository.CountProductsByNameAsync(productName, cancellationToken);
        var globalOffset = (pageIndex - 1) * pageSize;

        var results = new List<Product>(pageSize);

        // 1. DB part: only if this page starts inside the DB range
        if (globalOffset < dbTotal)
        {
            var fromDb = await _productsRepository.GetProductsByNameAsync(
                productName, pageIndex, pageSize, cancellationToken);
            results.AddRange(fromDb);
        }

        var missing = pageSize - results.Count;
        if (missing <= 0)
        {
            _logger.LogDebug("Page {Page} served fully from DB", pageIndex);
            return results;
        }

        // 2. OFF part: offset within the OFF result set
        //    - DB empty:            globalOffset
        //    - page partially DB:   0 (OFF starts from its beginning)
        //    - page fully past DB:  globalOffset - dbTotal
        var offOffset = globalOffset + results.Count - dbTotal;
        var offPage = offOffset / pageSize + 1;   // 1-based OFF page
        var skip = offOffset % pageSize;

        _logger.LogDebug("DB gave {DbCount}, fetching {Missing} from OFF (page {OffPage}, skip {Skip})",
            results.Count, missing, offPage, skip);

        var fromOff = new List<Product>();
        var current = await _productsSearchClient.SearchAsync(productName, offPage, pageSize, cancellationToken);
        fromOff.AddRange(current);

        // The slice can straddle two OFF pages when skip > 0
        if (skip + missing > fromOff.Count && current.Count == pageSize)
        {
            var next = await _productsSearchClient.SearchAsync(productName, offPage + 1, pageSize, cancellationToken);
            fromOff.AddRange(next);
        }

        results.AddRange(fromOff.Skip(skip).Take(missing));
        return results;
    }
}