using Ardalis.GuardClauses;
using CartIQ.Application.Common.Interfaces;
using CartIQ.Domain.Entities;
using CartIQ.Domain.Enums;
using CartIQ.Infrastructure.Data.Repositories.Shared;
using Microsoft.EntityFrameworkCore;

namespace CartIQ.Infrastructure.Data.Repositories;

public class ReceiptsRepository : IReceiptsRepository
{
    private readonly ApplicationDbContext _dbContext;
    public ReceiptsRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public Task<int> CountAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Receipts.CountAsync(cancellationToken);
    }

    public async Task<Receipt> AddEmptyAsync(Guid fileId, CancellationToken cancellationToken)
    {
        var emptyReceipt = new Receipt(fileId)
        {
            // TODO: fix ugly meess
            CreatedBy = "louay",
            Created =  DateTime.UtcNow,
            LastModifiedBy = "louay",
            LastModified =  DateTime.UtcNow,
        };
        
        _dbContext.Receipts.Add(emptyReceipt);
        await _dbContext.UpdateFileStateAsync(fileId, FileState.ReceiptCreated, cancellationToken);
        
        await  _dbContext.SaveChangesAsync(cancellationToken);
        
        return emptyReceipt;
    }

    public Task<List<Receipt>> GetReceiptsAsync(int pageIndex, int pageSize, CancellationToken cancellationToken)
    {
        return _dbContext.Receipts
            .Skip(pageIndex*pageSize)
            .Take(pageSize)
            .Include(i => i.FileMetadata)
            .Include(r => r.Items)
            .ThenInclude(i => i.Product)
            .ToListAsync(cancellationToken);
    }

    public async Task<Receipt> GetReceiptAsync(Guid id, CancellationToken cancellationToken)
    {
        // TODO: breakdown to builder patter, GetReceipts.With...().With....()
        var receipt = await _dbContext.GetReceiptQuery()
            .FirstOrDefaultAsync(receipt => receipt.Id == id, cancellationToken);
        
        Guard.Against.NotFound(id, receipt);
        
        return receipt;
    }
    public async Task<Receipt> GetReceiptDetailsAsync(Guid id, CancellationToken cancellationToken)
    {
        var receipt = await _dbContext.GetReceiptQuery()
            .Include(r => r.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        Guard.Against.NotFound(id, receipt);

        return receipt;
    }

    public async Task<bool> DeleteReceiptAsync(Guid id, CancellationToken cancellationToken)
    {
        var receipt = await GetReceiptAsync(id, cancellationToken);
        
        _dbContext.Receipts.Remove(receipt);
        
        return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> UpdateReceiptAsync(Guid receiptId,
        string newMerchant,
        string newCurrency,
        IReadOnlyList<Guid> itemIdsToDelete,
        IReadOnlyList<ReceiptItem> itemsToAdd,
        IReadOnlyList<ReceiptItem> itemsToUpdate,
        CancellationToken cancellationToken)
    {
        var receiptToUpdate = await GetReceiptAsync(receiptId, cancellationToken);

        var existingItems = receiptToUpdate.Items.ToDictionary(i => i.Id);
        var ownedCount = itemsToUpdate.Count(i => existingItems.ContainsKey(i.Id));

        Guard.Against.InvalidInput(
            itemsToUpdate,
            nameof(itemsToUpdate),
            items => ownedCount == items.Count,
            "One or more items do not belong to this receipt.");

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        receiptToUpdate.Currency = newCurrency;
        receiptToUpdate.Merchant = newMerchant;

        await _dbContext.DeleteReceiptItemsAsync(itemIdsToDelete, cancellationToken);
        _dbContext.AddReceiptItems(itemsToAdd, cancellationToken);
        foreach (var item in itemsToUpdate)
        {
            var existing = existingItems[item.Id];
            existing.ProductName = item.ProductName;
            existing.ProductPrice = item.ProductPrice;
            existing.ProductId = item.ProductId;
        }

        var saved = await _dbContext.SaveChangesAsync(cancellationToken) > 0;
        await transaction.CommitAsync(cancellationToken);
        return saved;
    }
}