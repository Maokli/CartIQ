using CartIQ.Application.Common.Models;
using MediatR;

namespace CartIQ.Application.Products.Commands;

public class AssignProductToReceiptItemCommand : IRequest<Result<object>>
{
    public Guid ProductId { get; set; }
    public Guid ReceiptItemId { get; set; }

    public AssignProductToReceiptItemCommand(Guid productId, Guid receiptItemId)
    {
        ProductId = productId;
        ReceiptItemId = receiptItemId;
    }
}