using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.Common.Models;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.Products.Commands;


public class AssignProductToReceiptItemCommandHandler
    : IRequestHandler<AssignProductToReceiptItemCommand, Result<object>>
{
    private readonly IReceiptItemsRepository _receiptItemsRepository;
    private readonly IProductsRepository _productsRepository;
    private readonly ILogger<AssignProductToReceiptItemCommandHandler> _logger;

    public AssignProductToReceiptItemCommandHandler(
        IReceiptItemsRepository receiptItemsRepository,
        IProductsRepository productsRepository,
        ILogger<AssignProductToReceiptItemCommandHandler> logger)
    {
        _receiptItemsRepository = receiptItemsRepository;
        _productsRepository = productsRepository;
        _logger = logger;
    }

    public async Task<Result<object>> Handle(
        AssignProductToReceiptItemCommand request, CancellationToken cancellationToken)
    {
        var receiptItem = await _receiptItemsRepository.GetByIdAsync(request.ReceiptItemId, cancellationToken);
        if (receiptItem is null)
            return Result<object>.Failure($"Receipt item {request.ReceiptItemId} not found");

        if (receiptItem.ProductId == request.ProductId)
            return Result<object>.Success(null); // already assigned, nothing to save

        var productExists = await _productsRepository.ExistsAsync(request.ProductId, cancellationToken);
        if (!productExists)
            return Result<object>.Failure($"Product {request.ProductId} not found");

        receiptItem.ProductId = request.ProductId; // or receiptItem.AssignProduct(...) if you have a domain method
        await _receiptItemsRepository.UpdateReceiptItemAsync(receiptItem, cancellationToken);

        _logger.LogInformation("Assigned product {ProductId} to receipt item {ReceiptItemId}",
            request.ProductId, request.ReceiptItemId);

        return Result<object>.Success(null);
    }
}