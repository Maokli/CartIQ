using CartIQ.Application.Products.Commands.AddProductMappings;
using CartIQ.Domain.Entities.Products;

namespace CartIQ.Application.Products.Interfaces;

public interface IProductMappingRepository
{
    Task<List<ProductMapping>> AddMappings(IReadOnlyList<AddProductMappingCommandDto> mappings, CancellationToken cancellationToken);
}