using CartIQ.Application.Files.Interfaces;
using CartIQ.Application.Receipts.DTOs;
using MediatR;

namespace CartIQ.Application.Receipts.Queries.GetReceiptImage;

public class GetReceiptImageQueryHandler : IRequestHandler<GetReceiptImageQuery, ReceiptImageDto>
{
    private readonly IFileUploadService _fileUploadService;
    public GetReceiptImageQueryHandler(IFileUploadService fileUploadService)
    {
        _fileUploadService = fileUploadService;
    }
    
    public async Task<ReceiptImageDto> Handle(GetReceiptImageQuery request, CancellationToken cancellationToken)
    {
        var stream = await _fileUploadService.GetFile(fileName: request.FileName, cancellationToken);
        var contentType = GetImageContentType(fileName: request.FileName);
        
        return new ReceiptImageDto(content: stream, contentType: contentType);
    }
    private string? GetImageContentType(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => null
        };
}