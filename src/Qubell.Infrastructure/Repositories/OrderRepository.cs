using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class OrderRepository(QubellDbContext db) : Repository<Order>(db), IOrderRepository
{
    public Task<int> CountPreparingBeforeAsync(Guid restaurantId, Guid branchId, long sequence, CancellationToken ct) => Db.Orders.CountAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && o.QueueSequence < sequence && o.Status == OrderStatus.Preparing, ct);
    public Task<BranchCounter?> CounterAsync(Guid restaurantId, Guid branchId, CancellationToken ct) => Db.BranchCounters.AsNoTracking().Where(c => c.BranchId == branchId).Join(Db.Branches.Where(b => b.RestaurantId == restaurantId && b.ArchivedAt == null), c => c.BranchId, b => b.Id, (c, b) => c).SingleOrDefaultAsync(ct);
    public async Task<BranchCounter?> LockCounterAsync(Guid restaurantId, Guid branchId, CancellationToken ct)
    {
        // Same lock order as branch archiving. No create can cross an archive commit.
        await Db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM branches WHERE restaurant_id={restaurantId} AND id={branchId} FOR UPDATE", ct);
        if (!await Db.Branches.AnyAsync(b => b.RestaurantId == restaurantId && b.Id == branchId && b.ArchivedAt == null, ct)) { return null; }
        return await Db.BranchCounters.FromSqlInterpolated($"SELECT * FROM branch_counters WHERE branch_id={branchId} FOR UPDATE").SingleOrDefaultAsync(ct);
    }
    public Task<Order?> LookupAsync(Guid restaurantId, Guid branchId, long run, int number, CancellationToken ct) => Db.Orders.SingleOrDefaultAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && o.Run == run && o.Number == number && (o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Ready), ct);
    public Task<Order?> LatestUnclaimedAsync(Guid restaurantId, Guid branchId, long run, DateTimeOffset cutoff, CancellationToken ct) =>
        Db.Orders.Where(o => o.RestaurantId == restaurantId && o.BranchId == branchId && o.Run == run &&
                 o.Status == OrderStatus.Preparing && o.BranchClaimedAt == null && o.CreatedAt >= cutoff)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.QueueSequence)
            .FirstOrDefaultAsync(ct);
    public Task<Order?> FindAsync(Guid restaurantId, Guid branchId, Guid id, CancellationToken ct) => Db.Orders.SingleOrDefaultAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && o.Id == id, ct);
    public Task<Order?> CreationAsync(Guid restaurantId, Guid branchId, Guid key, CancellationToken ct) => Db.Orders.SingleOrDefaultAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && o.CreationRequestId == key, ct);
    public Task<bool> ReservedAsync(Guid restaurantId, Guid branchId, long run, int number, Guid? except, CancellationToken ct) => Db.Orders.AnyAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && o.Number == number && (except == null || o.Id != except) && (o.Run == run || o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Ready), ct);
    public Task<bool> BlockersAsync(Guid restaurantId, Guid branchId, DateTimeOffset cutoff, CancellationToken ct) => Db.Orders.AnyAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && (o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Ready || o.Status == OrderStatus.Collected && o.CollectedAt > cutoff), ct);
    public Task<long> NextSequenceAsync(CancellationToken ct) => Db.Database.SqlQuery<long>($"""SELECT nextval('order_queue_seq') AS "Value" """).SingleAsync(ct);
    private IQueryable<Order> Query(Guid rid, Guid? bid, bool? active, string? status)
    {
        var q = Db.Orders.AsNoTracking().Where(o => o.RestaurantId == rid && (bid == null || o.BranchId == bid));
        if (active is { } a) { q = a ? q.Where(o => o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Ready) : q.Where(o => o.Status == OrderStatus.Collected || o.Status == OrderStatus.Cancelled); }
        if (status is not null) { var parsed = Enum.Parse<OrderStatus>(status, true); q = q.Where(o => o.Status == parsed); }
        return q;
    }
    public Task<List<Order>> ListAsync(Guid restaurantId, Guid? branchId, bool? active, string? status, int skip, int take, CancellationToken ct) => Query(restaurantId, branchId, active, status).OrderByDescending(o => o.QueueSequence).Skip(skip).Take(take).ToListAsync(ct);
    public Task<long> CountAsync(Guid restaurantId, Guid? branchId, bool? active, string? status, CancellationToken ct) => Query(restaurantId, branchId, active, status).LongCountAsync(ct);
    public void AddEvent(OrderEvent orderEvent) => Db.OrderEvents.Add(orderEvent);
    public void AddLink(GuestLink link) => Db.GuestLinks.Add(link);
    public void AddOutbox(NotificationOutboxItem item) => Db.NotificationOutbox.Add(item);
    public async Task ClearPushAsync(Guid restaurantId, Guid branchId, Guid orderId, CancellationToken ct) => await Db.PushSubscriptions.Where(s => s.RestaurantId == restaurantId && s.BranchId == branchId && s.OrderId == orderId).ExecuteDeleteAsync(ct);
    public async Task RevokeLinksAsync(Guid restaurantId, Guid branchId, Guid orderId, DateTimeOffset now, CancellationToken ct) => await Db.GuestLinks.Where(l => l.OrderId == orderId && l.Order.RestaurantId == restaurantId && l.Order.BranchId == branchId && l.RevokedAt == null).ExecuteUpdateAsync(s => s.SetProperty(l => l.RevokedAt, now), ct);
    public async Task ExpireOutboxAsync(Guid restaurantId, Guid branchId, Guid orderId, CancellationToken ct) => await Db.NotificationOutbox.Where(i => i.RestaurantId == restaurantId && i.BranchId == branchId && i.OrderId == orderId && (i.Status == OutboxStatus.Pending || i.Status == OutboxStatus.Processing)).ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, OutboxStatus.Expired), ct);
}

