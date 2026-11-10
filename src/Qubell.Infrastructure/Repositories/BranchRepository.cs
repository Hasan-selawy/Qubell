using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class BranchRepository(QubellDbContext db) : Repository<Branch>(db), IBranchRepository
{
    public Task<Branch?> FindAsync(Guid restaurantId, Guid id, bool admin, CancellationToken ct) => (admin ? Db.Branches.IgnoreQueryFilters() : Db.Branches).SingleOrDefaultAsync(b => b.RestaurantId == restaurantId && b.Id == id, ct);
    public Task<List<Branch>> ListAsync(Guid restaurantId, CancellationToken ct, bool admin = false) => (admin ? Db.Branches.IgnoreQueryFilters() : Db.Branches).AsNoTracking().Where(b => b.RestaurantId == restaurantId).OrderBy(b => b.Name).ToListAsync(ct);
    public Task<BranchAccount?> AccountAsync(Guid restaurantId, Guid id, bool admin, CancellationToken ct) => (admin ? Db.BranchAccounts.IgnoreQueryFilters() : Db.BranchAccounts).SingleOrDefaultAsync(a => a.RestaurantId == restaurantId && a.BranchId == id, ct);
    public async Task LockAsync(Guid restaurantId, Guid branchId, CancellationToken ct) => await Db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM branches WHERE restaurant_id = {restaurantId} AND id = {branchId} FOR UPDATE", ct);
    public Task<bool> HasBlockersAsync(Guid restaurantId, Guid branchId, DateTimeOffset cutoff, CancellationToken ct) => Db.Orders.IgnoreQueryFilters().AnyAsync(o => o.RestaurantId == restaurantId && o.BranchId == branchId && (o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Ready || o.Status == OrderStatus.Collected && o.CollectedAt > cutoff), ct);
    public void AddAccount(BranchAccount account) => Db.BranchAccounts.Add(account);
    public void AddCounter(BranchCounter counter) => Db.BranchCounters.Add(counter);
}
