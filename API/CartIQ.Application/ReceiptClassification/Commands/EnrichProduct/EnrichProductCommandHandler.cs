using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.Products.Commands;
using CartIQ.Application.Products.Queries;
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
    private readonly IReceiptsRepository _receiptsRepository;
    private readonly IReceiptItemsRepository _receiptItemsRepository;
    private readonly ISender _sender;

    public EnrichProductCommandHandler(ILogger<EnrichProductCommandHandler> logger,
        IReceiptsRepository receiptsRepository,
        IReceiptItemsRepository receiptItemsRepository,
        ISender sender)
    {
        _logger = logger;
        _receiptsRepository = receiptsRepository;
        _receiptItemsRepository = receiptItemsRepository;
        _sender = sender;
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

    private async Task<ProductEnrichmentResultDto> EnrichItems(
        IReadOnlyCollection<ReceiptItem> receiptItems, CancellationToken cancellationToken)
    {
        var result = new ProductEnrichmentResultDto();

        foreach (var receiptItem in receiptItems)
        {
            var searchResult = await _sender.Send(
                new SearchProductsQuery(searchTerm: receiptItem.ProductName, pageIndex: 1, pageSize: 1),
                cancellationToken);

            var product = searchResult.ResultItem.FirstOrDefault();
            if (product == null)
                continue;
            
            var assignResult = await _sender.Send(
                new AssignProductToReceiptItemCommand(product.Id, receiptItem.Id),
                cancellationToken);

            if (!assignResult.IsSuccess)
            {
                _logger.LogWarning("Could not assign product {ProductId} to receipt item {ReceiptItemId}: {Error}",
                    product.Id, receiptItem.Id, assignResult.Error);
                continue;
            }
            
            result.ProductEnrichmentResults.Add((receiptItem.Id, product.Id));
            receiptItem.ProductId = product.Id;
        }

        _logger.LogInformation("Receipt Items persisted successfully");

        return result;
    }
}