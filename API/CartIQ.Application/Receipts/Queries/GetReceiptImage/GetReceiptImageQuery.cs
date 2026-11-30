using CartIQ.Application.Receipts.DTOs;
using MediatR;

namespace CartIQ.Application.Receipts.Queries.GetReceiptImage;

public class GetReceiptImageQuery : IRequest<ReceiptImageDto>
{
    public string FileName { get; set; }

    public GetReceiptImageQuery(string fileName)
    {
        FileName = fileName;
    }
}