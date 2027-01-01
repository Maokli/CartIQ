using CartIQ.Application.Common.Models;
using MediatR;

namespace CartIQ.Application.Products.Commands.AddProductMappings;

public record AddProductMappingCommandDto(string productName, Guid productId);
public class AddProductMappingsCommand : IRequest<Result<object>>
{
    public IReadOnlyList<AddProductMappingCommandDto> ProductMappings { get; }

    public AddProductMappingsCommand(IReadOnlyList<AddProductMappingCommandDto> productMappings)
    {
        ProductMappings = productMappings;
    }
}