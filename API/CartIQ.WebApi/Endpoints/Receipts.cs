using Ardalis.GuardClauses;
using CartIQ.Application.Common.Models;
using CartIQ.Application.Products.Commands.AddProductMappings;
using CartIQ.Application.Receipts.Commands.DeleteReceipt;
using CartIQ.Application.Receipts.Commands.UpdateReceipt;
using CartIQ.Application.Receipts.DTOs;
using CartIQ.Application.Receipts.Queries.GetReceipt;
using CartIQ.Application.Receipts.Queries.GetReceiptImage;
using CartIQ.Application.Receipts.Queries.GetReceipts;
using CartIQ.WebApi.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CartIQ.WebApi.Endpoints;

public class Receipts : IEndpointGroup
{
    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetReceipts);
        groupBuilder.MapGet(GetReceiptDetails, "{id}");
        groupBuilder.MapPatch(UpdateReceipt, "Update");
        groupBuilder.MapGet(GetReceiptImage, "Image/{fileName}");
        groupBuilder.MapDelete(DeleteReceipt, "{id}");
    }

    [EndpointSummary("Get a list of receipts.")]
    [EndpointDescription("Gets the list of receipts of authorized user following pagination params.")]
    public static async Task<Ok<Result<PaginationResult<ReceiptDto>>>> GetReceipts(ISender sender, int pageIndex, int pageSize, CancellationToken cancellationToken)
    {
        var query = new GetReceiptsQuery(pageIndex, pageSize);
        var receipts = await sender.Send(query, cancellationToken);
        
        return TypedResults.Ok(receipts);
    }
    
    [EndpointSummary("Get receipt details.")]
    [EndpointDescription("Gets the details for a given receipt along with its items.")]
    public static async Task<Ok<Result<ReceiptDetailsDto>>> GetReceiptDetails(ISender sender, Guid Id, CancellationToken cancellationToken)
    {
        var query = new GetReceiptDetailsQuery(Id);
        var receiptDetails = await sender.Send(query, cancellationToken);
        
        return TypedResults.Ok(receiptDetails);
    }
    
    [EndpointSummary("Get receipt image.")]
    [EndpointDescription("Gets the image for a given receipt.")]
    public static async Task<Results<NotFound, FileStreamHttpResult>> GetReceiptImage(ISender sender, string fileName, CancellationToken cancellationToken)
    {
        try
        {
            var query = new GetReceiptImageQuery(fileName);
            var receiptImage = await sender.Send(query, cancellationToken);

            return TypedResults.File(receiptImage.Content, receiptImage.ContentType, enableRangeProcessing: true);
        }
        catch (NotFoundException)
        {
            return TypedResults.NotFound();
        }
    }
    
    [EndpointSummary("Delete receipt.")]
    [EndpointDescription("Deletes a receipt with a given Id.")]
    public static async Task<Results<BadRequest, NoContent>> DeleteReceipt(ISender sender, Guid Id, CancellationToken cancellationToken)
    {
        var command = new DeleteReceiptCommand(Id);
        var result = await sender.Send(command, cancellationToken);
        
        if(!result.ResultItem)
            return TypedResults.BadRequest();
        
        return TypedResults.NoContent();
    }
    
    
    [EndpointSummary("Update receipt.")]
    [EndpointDescription("Updates a receipt with a given Id.")]
    public static async Task<Results<BadRequest, NoContent>> UpdateReceipt(ISender sender, UpdateReceiptCommand command, CancellationToken cancellationToken)
    {
        // 1. Update Receipt
        var result = await sender.Send(command, cancellationToken);
        
        if(!result.ResultItem)
            return TypedResults.BadRequest();
        
        // 2. Create mapping records for manual corrections
        var mappingsToCreate = command.ItemsToAdd.Concat(command.ItemsToUpdate)
            .Select(item => new AddProductMappingCommandDto(item.ProductName, item.Product!.Id)) // We can assume this will always have a value
            .ToList();
        var addProductMappingsCommand = new AddProductMappingsCommand(mappingsToCreate);
        await sender.Send(addProductMappingsCommand, cancellationToken);
        
        return TypedResults.NoContent();
    }
}