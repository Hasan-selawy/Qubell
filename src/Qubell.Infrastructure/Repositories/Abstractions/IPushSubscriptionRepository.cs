using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IPushSubscriptionRepository : IRepository<PushSubscription>
{
    Task<PushSubscription?> FindAsync(Guid restaurantId, Guid orderId, string endpoint, CancellationToken ct);
    Task<PushSubscription?> FindAsync(Guid restaurantId, Guid orderId, Guid id, CancellationToken ct);
    Task<int> CountAsync(Guid restaurantId, Guid orderId, CancellationToken ct);
}
