using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
using Microsoft.Extensions.Logging;
using System.Linq;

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
    
    public async Task<IReadOnlyList<Product>> RetrieveAsync(string productName, CancellationToken cancellationToken, int maxResults = 5)
    {
        productName = StringUtils.Normalize(productName);
        var resultsFromDb = await _productsRepository.GetProductsByNameAsync(productName, cancellationToken, maxResults);

        if (resultsFromDb.Count() > 0)
        {
            _logger.LogDebug("Retrieved results from DB");

            return resultsFromDb;
        }
        
        _logger.LogDebug("No results found from DB");
        var resultsFromClient = await _productsSearchClient.SearchAsync(productName, cancellationToken, maxResults);
        
        return resultsFromClient;
    }
}