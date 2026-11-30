namespace CartIQ.Application.Receipts.DTOs;

public class ReceiptImageDto
{
    public Stream Content { get; set; }
    public string ContentType { get; set; }

    public ReceiptImageDto(Stream content, string contentType)
    {
        Content = content;
        ContentType = contentType;
    }
}