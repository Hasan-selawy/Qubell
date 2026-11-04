using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class GuestLinkRepository(QubellDbContext db) : IGuestLinkRepository
{
    public Task<GuestLink?> ResolveAsync(Guid restaurantId, byte[] hash, DateTimeOffset now, CancellationToken ct) => db.GuestLinks.AsNoTracking().Include(l => l.Order).SingleOrDefaultAsync(l => l.Order.RestaurantId == restaurantId && l.TokenHash == hash && l.ExpiresAt > now && l.RevokedAt == null, ct);
}
