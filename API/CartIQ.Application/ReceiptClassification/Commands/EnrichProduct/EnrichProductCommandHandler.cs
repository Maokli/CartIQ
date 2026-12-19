using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.ReceiptClassification.Commands.ClassifyReceipt;
using CartIQ.Application.ReceiptClassification.DTOs;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Domain.Entities;
using CartIQ.Domain.Entities.Products;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.ReceiptClassification.Commands.EnrichProduct;

public class EnrichProductCommandHandler: IRequestHandler<EnrichProductCommand, ProductEnrichmentResultDto>
{
    private readonly ILogger<EnrichProductCommandHandler> _logger;
    private readonly IProductsRetrieveService _productsRetrieveService;
    private readonly IReceiptsRepository _receiptsRepository;
    private readonly IReceiptItemsRepository _receiptItemsRepository;
    private readonly IProductsRepository _productsRepository;

    public EnrichProductCommandHandler(ILogger<EnrichProductCommandHandler> logger,
        IProductsRetrieveService productsRetrieveService,
        IReceiptsRepository receiptsRepository,
        IReceiptItemsRepository receiptItemsRepository,
        IProductsRepository productsRepository)
    {
        _logger = logger;
        _productsRetrieveService = productsRetrieveService;
        _receiptsRepository = receiptsRepository;
        _receiptItemsRepository = receiptItemsRepository;
        _productsRepository = productsRepository;
    }
    
    public async Task<ProductEnrichmentResultDto> Handle(EnrichProductCommand request, CancellationToken cancellationToken)
    {
        var receipt = await _receiptsRepository.GetReceiptAsync(request.ReceiptId, cancellationToken);
        var rawOcrResult = receipt.Items;
        Guard.Against.NullOrEmpty(rawOcrResult, nameof(rawOcrResult), "Cannot enrich receipt with no items");
        
        _logger.LogInformation("Started enrichment for receipt {id}", receipt.Id);
        var enrichmentResult = await EnrichItems(rawOcrResult,  cancellationToken);
        _logger.LogInformation("Finished enrichment for receipt {id}", receipt.Id);
        _logger.LogDebug("Enrichment result for receipt {id}: \n {result}", receipt.Id, enrichmentResult);
        
        return enrichmentResult;
    }

    private async Task<ProductEnrichmentResultDto> EnrichItems(IReadOnlyCollection<ReceiptItem> receiptItems,
        CancellationToken cancellationToken)
    {
        var result = new ProductEnrichmentResultDto();
        var productsToAdd = new List<Product>();

        foreach (var receiptItem in receiptItems)
        {
            var candidateProducts = await _productsRetrieveService.RetrieveAsync(receiptItem.ProductName, cancellationToken: cancellationToken);
            var enrichmentResult = candidateProducts.FirstOrDefault();
            result.ProductEnrichmentResults.Add((receiptItem.Id, enrichmentResult));
            
            if(enrichmentResult != default)
                productsToAdd.AddRange(candidateProducts);
        }
        
        // Persist entire search result
        await _productsRepository.AddProductsAsync(productsToAdd, cancellationToken);
        _logger.LogInformation("Products persisted successfully");

        foreach (var productEnrichmentResult in result.ProductEnrichmentResults)
        {
            var receiptItem = receiptItems.First(item => item.Id == productEnrichmentResult.itemId);
            receiptItem.ProductId = productEnrichmentResult.classificationResult?.Id;
        }
        await _receiptItemsRepository.UpdateReceiptItemsAsync(receiptItems, cancellationToken);
        _logger.LogInformation("Receipt Items persisted successfully");
        return result;
    }
}