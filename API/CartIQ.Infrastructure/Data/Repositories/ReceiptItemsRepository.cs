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
            .Where(receiptItem => ids.Contains(receiptItem.Id))
            .ToListAsync(cancellationToken);
        
        foreach (var id in ids)
        {
            var receiptItem = receiptItems.FirstOrDefault(receiptItem => receiptItem.Id == id);
            Guard.Against.Null(receiptItem, nameof(receiptItem), $"Receipt Item {id} Not Found ");
        }
        
        return receiptItems;
    }
    
    public async Task<ReceiptItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.ReceiptItems
            .FirstOrDefaultAsync(receiptItem => receiptItem.Id == id, cancellationToken);
    }

    public async Task UpdateReceiptItemAsync(ReceiptItem receiptItem, CancellationToken cancellationToken)
    {
        Guard.Against.Null(receiptItem, nameof(receiptItem));

        // Tracked entities (e.g. loaded via GetByIdAsync) are already change-tracked.
        // Only attach/mark as modified when the instance came from outside this context.
        if (_dbContext.Entry(receiptItem).State == EntityState.Detached)
        {
            _dbContext.ReceiptItems.Update(receiptItem);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}