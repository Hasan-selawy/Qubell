using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IBranchRepository : IRepository<Branch>
{
    Task<Branch?> FindAsync(Guid restaurantId, Guid id, bool admin, CancellationToken ct);
    Task<List<Branch>> ListAsync(Guid restaurantId, CancellationToken ct, bool admin = false);
    Task<BranchAccount?> AccountAsync(Guid restaurantId, Guid id, bool admin, CancellationToken ct);
    Task LockAsync(Guid restaurantId, Guid branchId, CancellationToken ct);
    Task<bool> HasBlockersAsync(Guid restaurantId, Guid branchId, DateTimeOffset cutoff, CancellationToken ct);
    void AddAccount(BranchAccount account);
    void AddCounter(BranchCounter counter);
}
