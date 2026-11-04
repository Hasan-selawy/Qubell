using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.UnitOfWork.Abstractions;

namespace Qubell.Infrastructure.UnitOfWork;

public sealed class UnitOfWork(QubellDbContext db) : IUnitOfWork
{
    public async Task BeginAsync(CancellationToken ct) => await db.Database.BeginTransactionAsync(ct);

    public async Task CommitAsync(CancellationToken ct)
    {
        var notifyOutbox = db.ChangeTracker.Entries<NotificationOutboxItem>().Any(e => e.State == EntityState.Added);
        await db.SaveChangesAsync(ct);
        if (notifyOutbox)
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_notify('outbox', '')", ct);
        }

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
