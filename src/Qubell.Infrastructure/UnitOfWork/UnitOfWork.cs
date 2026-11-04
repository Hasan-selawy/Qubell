using Microsoft.EntityFrameworkCore.Storage;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
namespace Qubell.Infrastructure.UnitOfWork;

public sealed class UnitOfWork(QubellDbContext db) : IUnitOfWork
{
    public async Task BeginAsync(CancellationToken ct) => await db.Database.BeginTransactionAsync(ct);
    public async Task CommitAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        if (db.Database.CurrentTransaction is { } transaction)
        {
            await transaction.CommitAsync(ct);
            await transaction.DisposeAsync();
        }
    }
    public async Task RollbackAsync(CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is { } transaction)
        {
            await transaction.RollbackAsync(ct);
            await transaction.DisposeAsync();
        }
        db.ChangeTracker.Clear();
    }
}
