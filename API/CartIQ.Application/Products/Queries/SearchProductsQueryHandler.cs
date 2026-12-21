using AutoMapper;
using CartIQ.Application.Common.Models;
using CartIQ.Application.Products.DTOs;
using CartIQ.Application.Products.Interfaces;
using MediatR;

namespace CartIQ.Application.Products.Queries;

public class SearchProductsQueryHandler
    : IRequestHandler<SearchProductsQuery, Result<IReadOnlyCollection<ProductDto>>>
{
    private readonly IProductsResolver _productsResolver;
    private readonly IMapper _mapper;

    public SearchProductsQueryHandler(IProductsResolver productsResolver, IMapper mapper)
    {
        _productsResolver = productsResolver;
        _mapper = mapper;
    }

    public async Task<Result<IReadOnlyCollection<ProductDto>>> Handle(
        SearchProductsQuery request, CancellationToken cancellationToken)
    {
        var products = await _productsResolver.ResolveAsync(
            request.SearchTerm, request.PageIndex, request.PageSize, cancellationToken);

        // Map after resolving, so the DTOs carry the final Ids
        var items = _mapper.Map<IReadOnlyList<ProductDto>>(products);

        return Result<IReadOnlyCollection<ProductDto>>.Success(items);
    }
}
