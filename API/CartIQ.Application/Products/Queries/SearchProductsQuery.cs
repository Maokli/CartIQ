using CartIQ.Application.Common.Models;
using CartIQ.Application.Products.DTOs;
using MediatR;

namespace CartIQ.Application.Products.Queries;

public class SearchProductsQuery : IRequest<Result<IReadOnlyCollection<ProductDto>>>
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public string SearchTerm { get; set; }

    public SearchProductsQuery(int pageIndex, int pageSize, string searchTerm)
    {
        PageIndex = pageIndex;
        PageSize = pageSize;
        SearchTerm = searchTerm;
    }
}