using CartIQ.Application.Common.Models;
using MediatR;

namespace CartIQ.Application.Receipts.Commands.UpdateReceipt;
public class ReceiptItemDto
{
    public Guid Id { get; set; }
    public required string ProductName { get; set; }
    public double ProductPrice { get; set; }
    public ProductDto? Product { get; set; }
}

public class ProductDto
{
    public Guid Id { get; set; }
}

public class UpdateReceiptCommand : IRequest<Result<bool>>
{
    public Guid Id { get; set; }
    public string Merchant { get; set; }
    public string Currency { get; set; }
    public IReadOnlyCollection<ReceiptItemDto> ItemsToDelete { get; set; }
    public IReadOnlyCollection<ReceiptItemDto> ItemsToAdd { get; set; }
    public IReadOnlyCollection<ReceiptItemDto> ItemsToUpdate { get; set; }
}