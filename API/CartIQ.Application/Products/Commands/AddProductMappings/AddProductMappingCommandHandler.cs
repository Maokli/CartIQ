using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Application.Common.Models;
using CartIQ.Application.Products.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CartIQ.Application.Products.Commands.AddProductMappings;

public class AddProductMappingCommandHandler : IRequestHandler<AddProductMappingsCommand, Result<object>>
{
    private readonly IProductMappingRepository _productMappingRepository;
    private readonly IProductsRepository _productsRepository;
    private readonly ILogger<AddProductMappingCommandHandler> _logger;

    public AddProductMappingCommandHandler(IProductMappingRepository productMappingRepository,  
        IProductsRepository productsRepository, 
        ILogger<AddProductMappingCommandHandler> logger)
    {
        _productMappingRepository = productMappingRepository;
        _productsRepository = productsRepository;
        _logger = logger;
    }
    
    public async Task<Result<object>> Handle(AddProductMappingsCommand request, CancellationToken cancellationToken)
    {
        await ValidateProductsExistAsync(request.ProductMappings, cancellationToken);
        
        _logger.LogInformation($"Adding product mapping {request.ProductMappings.Count} products");
        var addedMappings = await _productMappingRepository.AddMappings(request.ProductMappings, cancellationToken);
        _logger.LogInformation($"Successfully added product mapping {addedMappings.Count} products");
        
        return Result<object>.Success(null);
    }

    private async Task ValidateProductsExistAsync(IReadOnlyList<AddProductMappingCommandDto> productMappings, CancellationToken cancellationToken)
    {
        var productIds = productMappings.Select(dto => dto.productId).ToList();
        
        var missingProductIds = await _productsRepository.ExistsAsync(productIds, cancellationToken);
        
        if (missingProductIds.Any())
        {
            var message = $"These products were not foud:  {string.Join(",", missingProductIds)}";
            
            _logger.LogError(message);
            throw new ValidationException(message);
        }
    }
}