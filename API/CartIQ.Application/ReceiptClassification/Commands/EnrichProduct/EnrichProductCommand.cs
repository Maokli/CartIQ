using CartIQ.Application.ReceiptClassification.DTOs;
using MediatR;

namespace CartIQ.Application.ReceiptClassification.Commands.EnrichProduct;

public class EnrichProductCommand : IRequest<ProductEnrichmentResultDto>
{
    public Guid ReceiptId { get; }

    public EnrichProductCommand(Guid receiptId)
    {
        ReceiptId = receiptId;
    }
}