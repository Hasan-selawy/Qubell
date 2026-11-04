using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class PushSubscriptionRepository(QubellDbContext db) : Repository<PushSubscription>(db), IPushSubscriptionRepository
{
    public Task<PushSubscription?> FindAsync(Guid restaurantId, Guid orderId, string endpoint, CancellationToken ct) => Db.PushSubscriptions.SingleOrDefaultAsync(s => s.RestaurantId == restaurantId && s.OrderId == orderId && s.Endpoint == endpoint, ct);
    public Task<PushSubscription?> FindAsync(Guid restaurantId, Guid orderId, Guid id, CancellationToken ct) => Db.PushSubscriptions.SingleOrDefaultAsync(s => s.RestaurantId == restaurantId && s.OrderId == orderId && s.Id == id, ct);
    public Task<int> CountAsync(Guid restaurantId, Guid orderId, CancellationToken ct) => Db.PushSubscriptions.CountAsync(s => s.RestaurantId == restaurantId && s.OrderId == orderId, ct);
}
