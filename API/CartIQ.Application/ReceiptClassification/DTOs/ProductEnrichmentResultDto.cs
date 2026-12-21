using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.ReceiptClassification.DTOs;

public class ProductEnrichmentResultDto
{
    public List<(Guid itemId, Guid productId)> ProductEnrichmentResults{ get; set; }

    public ProductEnrichmentResultDto()
    {
        ProductEnrichmentResults = new List<(Guid itemId, Guid productId)>();
    }
}