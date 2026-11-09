using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Repositories.Abstractions;

public interface IDemoRepository
{
    Task PurgeAsync(DateTimeOffset now, CancellationToken ct);
    Task<bool> BudgetAsync(string key, DateTimeOffset window, int limit, CancellationToken ct);
    Task<DemoSession?> SessionAsync(string hash, CancellationToken ct);
    Task<DemoSession?> SessionByIdAsync(Guid id, CancellationToken ct);
    Task<List<DemoOrder>> OrdersAsync(Guid sessionId, CancellationToken ct);
    Task<DemoOrder?> GuestAsync(string hash, CancellationToken ct);
    void Add(DemoSession session);
    void Add(DemoOrder order);
    void Remove(DemoSession session);
}
