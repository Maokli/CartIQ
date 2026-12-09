using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Domain.Entities;
using CartIQ.Infrastructure.Data.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace CartIQ.Infrastructure.Data.Repositories;

public class ReceiptItemsRepository : IReceiptItemsRepository
{
    private readonly ApplicationDbContext _dbContext;
    public ReceiptItemsRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<bool> DeleteReceiptItemsAsync(IEnumerable<Guid> receiptItemIds, CancellationToken cancellationToken)
    {
        await _dbContext.DeleteReceiptItemsAsync(receiptItemIds, cancellationToken);
        
        var result = await _dbContext.SaveChangesAsync(cancellationToken);
        if (result <= 0)
        {
            throw new DbUpdateException();
        }

        return true;
    }

    public async Task<List<ReceiptItem>> AddReceiptItemsAsync(List<ReceiptItem> receiptItems, CancellationToken cancellationToken)
    {
        _dbContext.AddReceiptItems(receiptItems, cancellationToken);
        var result = await _dbContext.SaveChangesAsync(cancellationToken);

        if (result <= 0)
        {
            throw new DbUpdateException();
        }
        
        return receiptItems;
    }

    public async Task<List<ReceiptItem>> GetReceiptItemsAsync(List<Guid> ids,
        CancellationToken cancellationToken)
    {
        var receiptItems = await _dbContext.ReceiptItems
            .Where(receiptItem => ids.Contains(receiptItem.ReceiptId))
            .ToListAsync(cancellationToken);
        
        foreach (var id in ids)
        {
            var receiptItem = receiptItems.FirstOrDefault(receiptItem => receiptItem.ReceiptId == id);
            Guard.Against.Null(receiptItem, nameof(receiptItem), $"Receipt Item {id} Not Found ");
        }
        
        return receiptItems;
    }

    public async Task<List<ReceiptItem>> UpdateReceiptItemsAsync(IReadOnlyCollection<ReceiptItem> receiptItems, CancellationToken cancellationToken)
    {
        var ids = receiptItems.Select(item => item.Id).ToList();
        var receiptItemsInDb = await GetReceiptItemsAsync(ids, cancellationToken);

        foreach (var receiptItemInDb in receiptItemsInDb)
        {
            var receiptItem = receiptItems.First(receiptItem => receiptItem.Id == receiptItemInDb.Id);
            receiptItemInDb.ProductId = receiptItem.ProductId;
            receiptItemInDb.ProductName = receiptItem.ProductName;
            receiptItemInDb.ProductPrice = receiptItem.ProductPrice;
            
            _dbContext.ReceiptItems.Update(receiptItemInDb);
        }
        
        await _dbContext.SaveChangesAsync(cancellationToken);
        return receiptItemsInDb;
    }
}