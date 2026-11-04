using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IAccountRepository : IRepository<AppUser>
{
    Task<AppUser?> FindAsync(string normalizedName, CancellationToken ct);
    Task<AppUser?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> BelongsAsync(Guid userId, Guid restaurantId, CancellationToken ct);
    Task<BranchAccount?> BranchAsync(Guid userId, Guid restaurantId, CancellationToken ct);
    Task<List<AppUser>> ListOwnersAsync(CancellationToken ct);
    Task<UserSession?> SessionAsync(Guid id, CancellationToken ct);
    Task LockThrottleAsync(string key, CancellationToken ct);
    Task<LoginThrottle?> ThrottleAsync(string key, CancellationToken ct);
    void AddThrottle(LoginThrottle throttle);
    void AddSession(UserSession session);
    Task RevokeAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    void Audit(AdminAuditLog audit);
}
