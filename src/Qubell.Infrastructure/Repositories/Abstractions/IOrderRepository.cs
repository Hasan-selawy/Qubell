using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IOrderRepository : IRepository<Order>
{
    Task<int> CountPreparingBeforeAsync(Guid restaurantId, Guid branchId, long sequence, CancellationToken ct);
    Task<Order?> LookupAsync(Guid restaurantId, Guid branchId, long run, int number, CancellationToken ct);
    Task<Order?> LatestUnclaimedAsync(Guid restaurantId, Guid branchId, long run, DateTimeOffset cutoff, CancellationToken ct);
    Task<BranchCounter?> CounterAsync(Guid restaurantId, Guid branchId, CancellationToken ct);
    Task<BranchCounter?> LockCounterAsync(Guid restaurantId, Guid branchId, CancellationToken ct);
    Task<Order?> FindAsync(Guid restaurantId, Guid branchId, Guid id, CancellationToken ct);
    Task<Order?> CreationAsync(Guid restaurantId, Guid branchId, Guid key, CancellationToken ct);
    Task<bool> ReservedAsync(Guid restaurantId, Guid branchId, long run, int number, Guid? except, CancellationToken ct);
    Task<bool> BlockersAsync(Guid restaurantId, Guid branchId, DateTimeOffset cutoff, CancellationToken ct);
    Task<long> NextSequenceAsync(CancellationToken ct);
    Task<List<Order>> ListAsync(Guid restaurantId, Guid? branchId, bool? active, string? status, int skip, int take, CancellationToken ct);
    Task<long> CountAsync(Guid restaurantId, Guid? branchId, bool? active, string? status, CancellationToken ct);
    void AddEvent(OrderEvent orderEvent);
    void AddLink(GuestLink link);
    void AddOutbox(NotificationOutboxItem item);
    Task ClearPushAsync(Guid restaurantId, Guid branchId, Guid orderId, CancellationToken ct);
    Task RevokeLinksAsync(Guid restaurantId, Guid branchId, Guid orderId, DateTimeOffset now, CancellationToken ct);
    Task ExpireOutboxAsync(Guid restaurantId, Guid branchId, Guid orderId, CancellationToken ct);
}
