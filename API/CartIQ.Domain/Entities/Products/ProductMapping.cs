using CartIQ.Domain.Common;

namespace CartIQ.Domain.Entities.Products;
/// <summary>
/// Tracks product names manually assigned to given products
/// </summary>
public class ProductMapping : BaseAuditableEntity
{
    public string ProductName { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; }
}