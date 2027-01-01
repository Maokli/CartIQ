using CartIQ.Application.Common.Models;
using CartIQ.Application.Products.Commands;
using CartIQ.Application.Products.DTOs;
using CartIQ.Application.Products.Queries;
using CartIQ.WebApi.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CartIQ.WebApi.Endpoints;

public class Products : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(SearchProducts, "Search");
        groupBuilder.MapPatch(AssignProductToReceiptItem, "Assign");
    }

    [EndpointSummary("Search products.")]
    [EndpointDescription("Searches products by name. Products found externally are persisted, so results always carry a product Id.")]
    public static async Task<Ok<Result<IReadOnlyCollection<ProductDto>>>> SearchProducts(
        ISender sender, string productName, int pageIndex = 1, int pageSize = 10, CancellationToken cancellationToken = default)
    {
        var query = new SearchProductsQuery(pageIndex, pageSize, productName);
        var products = await sender.Send(query, cancellationToken);

        return TypedResults.Ok(products);
    }

    [EndpointSummary("Assign product to receipt item.")]
    [EndpointDescription("Links an existing product to a receipt item.")]
    public static async Task<Results<BadRequest, NoContent>> AssignProductToReceiptItem(
        ISender sender, AssignProductToReceiptItemCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);

        if (!result.IsSuccess)
            return TypedResults.BadRequest();

        return TypedResults.NoContent();
    }
}