using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class AccountRepository(QubellDbContext db) : Repository<AppUser>(db), IAccountRepository
{
    public Task<AppUser?> FindAsync(string normalizedName, CancellationToken ct) => Db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE normalized_user_name={normalizedName} OR normalized_email={normalizedName} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<AppUser?> FindAsync(Guid id, CancellationToken ct) => Db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id={id} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<bool> BelongsAsync(Guid userId, Guid restaurantId, CancellationToken ct) => Db.RestaurantOwners.AsNoTracking().AnyAsync(o => o.UserId == userId && o.RestaurantId == restaurantId, ct);
    public Task<BranchAccount?> BranchAsync(Guid userId, Guid restaurantId, CancellationToken ct) => Db.BranchAccounts.AsNoTracking().Where(a => a.UserId == userId && a.RestaurantId == restaurantId).Join(Db.Branches.Where(b => b.ArchivedAt == null), a => a.BranchId, b => b.Id, (a, b) => a).SingleOrDefaultAsync(ct);
    public Task<List<AppUser>> ListOwnersAsync(CancellationToken ct) => Db.Users.AsNoTracking().Where(u => u.Kind == AccountKind.Owner).OrderBy(u => u.UserName).ToListAsync(ct);
    public Task<UserSession?> SessionAsync(Guid id, CancellationToken ct) => Db.UserSessions.SingleOrDefaultAsync(s => s.Id == id, ct);
    public async Task LockThrottleAsync(string key, CancellationToken ct) => await Db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
    public Task<LoginThrottle?> ThrottleAsync(string key, CancellationToken ct) => Db.LoginThrottles.SingleOrDefaultAsync(t => t.Key == key, ct);
    public void AddThrottle(LoginThrottle throttle) => Db.LoginThrottles.Add(throttle);
    public void AddSession(UserSession session) => Db.UserSessions.Add(session);
    public async Task RevokeAsync(Guid userId, DateTimeOffset now, CancellationToken ct) => await Db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), ct);
    public void Audit(AdminAuditLog audit) => Db.AdminAuditLogs.Add(audit);
}
