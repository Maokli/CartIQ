using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.Products.Commands;
using CartIQ.Application.Products.DTOs;
using CartIQ.Application.Products.Interfaces;
using CartIQ.Application.Products.Queries;
using CartIQ.Application.ReceiptClassification.Commands.ClassifyReceipt;
using CartIQ.Application.ReceiptClassification.DTOs;
using CartIQ.Application.ReceiptClassification.Interfaces;
using CartIQ.Domain.Entities;
using CartIQ.Domain.Entities.Products;
using CartIQ.Domain.Utils;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.ReceiptClassification.Commands.EnrichProduct;

public class EnrichProductCommandHandler: IRequestHandler<EnrichProductCommand, ProductEnrichmentResultDto>
{
    private readonly ILogger<EnrichProductCommandHandler> _logger;
    private readonly IReceiptsRepository _receiptsRepository;
    private readonly IProductMappingRepository _productMappingRepository;
    private readonly ISender _sender;

    public EnrichProductCommandHandler(ILogger<EnrichProductCommandHandler> logger,
        IReceiptsRepository receiptsRepository,
        IProductMappingRepository productMappingRepository,
        ISender sender)
    {
        _logger = logger;
        _receiptsRepository = receiptsRepository;
        _productMappingRepository = productMappingRepository;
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
    IReadOnlyCollection<ReceiptItem> receiptItems,
    CancellationToken cancellationToken)
    {
        var result = new ProductEnrichmentResultDto();

        if (receiptItems.Count == 0)
            return result;

        // 1. Load existing mappings in a single query
        var normalizedNames = receiptItems
            .Select(x => StringUtils.Normalize(x.ProductName))
            .Distinct()
            .ToList();

        var mappings = await _productMappingRepository
            .GetByProductNamesAsync(normalizedNames, cancellationToken);

        var mappingLookup = mappings.ToDictionary(
            x => x.ProductName,
            x => x.Product);

        // 2. Process receipt items
        foreach (var receiptItem in receiptItems)
        {
            var normalizedName = StringUtils.Normalize(receiptItem.ProductName);

            var productId = await ResolveProductAsync(
                normalizedName,
                mappingLookup,
                cancellationToken);

            if (!productId.HasValue)
                continue;

            await AssignProductAsync(
                receiptItem,
                productId!.Value,
                result,
                cancellationToken);
        }

        _logger.LogInformation(
            "Product enrichment completed. {EnrichedCount}/{TotalCount} items enriched",
            result.ProductEnrichmentResults.Count,
            receiptItems.Count);

        return result;
    }

    private async Task<Guid?> ResolveProductAsync(
        string normalizedName,
        IReadOnlyDictionary<string, Product> mappingLookup,
        CancellationToken cancellationToken)
    {
        // 1. Check existing mappings
        if (mappingLookup.TryGetValue(normalizedName, out var mappedProduct))
            return mappedProduct.Id;

        // 2. Fall back to product search (DB + OFF)
        var searchResult = await _sender.Send(
            new SearchProductsQuery(
                searchTerm: normalizedName,
                pageIndex: 1,
                pageSize: 1),
            cancellationToken);

        return searchResult.ResultItem.FirstOrDefault()?.Id;
    }

    private async Task AssignProductAsync(
        ReceiptItem receiptItem,
        Guid productId,
        ProductEnrichmentResultDto result,
        CancellationToken cancellationToken)
    {
        var assignResult = await _sender.Send(
            new AssignProductToReceiptItemCommand(
                productId,
                receiptItem.Id),
            cancellationToken);

        if (!assignResult.IsSuccess)
        {
            _logger.LogWarning(
                "Could not assign product {ProductId} to receipt item {ReceiptItemId}: {Error}",
                productId,
                receiptItem.Id,
                assignResult.Error);

            return;
        }

        receiptItem.ProductId = productId;

        result.ProductEnrichmentResults.Add(
            (receiptItem.Id, productId));
    }
}