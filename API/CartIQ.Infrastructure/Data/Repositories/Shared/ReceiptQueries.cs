using CartIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CartIQ.Infrastructure.Data.Repositories.Shared;

public static class ReceiptQueries
{
    public static IQueryable<Receipt> GetReceiptQuery(this ApplicationDbContext dbContext)
    {
        return dbContext.Receipts
            .Include(r => r.Items)
            .Include(r => r.FileMetadata)
            .Include(r => r.RawOcrResult);
    }
}