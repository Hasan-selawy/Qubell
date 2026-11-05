using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
namespace Qubell.Infrastructure.Repositories;

public sealed class DemoRepository(QubellDbContext db) : IDemoRepository
{
    public async Task PurgeAsync(DateTimeOffset now, CancellationToken ct)
    {
        await db.Set<DemoSession>().Where(x => x.ExpiresAt <= now).ExecuteDeleteAsync(ct);
        await db.Set<DemoBudget>().Where(x => x.Window < now.AddHours(-1)).ExecuteDeleteAsync(ct);
    }
    public async Task<bool> BudgetAsync(string key, DateTimeOffset window, int limit, CancellationToken ct) =>
    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO demo_budgets (key, \"window\", used) VALUES ({key}, {window}, 1) ON CONFLICT (key, \"window\") DO UPDATE SET used = demo_budgets.used + 1 WHERE demo_budgets.used < {limit}", ct) == 1;
    public Task<DemoSession?> SessionAsync(string hash, CancellationToken ct) => db.Set<DemoSession>().FromSqlInterpolated($"SELECT * FROM demo_sessions WHERE counter_hash = {hash} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<DemoSession?> SessionByIdAsync(Guid id, CancellationToken ct) => db.Set<DemoSession>().SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<List<DemoOrder>> OrdersAsync(Guid sessionId, CancellationToken ct) => db.Set<DemoOrder>().Where(x => x.SessionId == sessionId).OrderBy(x => x.Sequence).ToListAsync(ct);
    public Task<DemoOrder?> GuestAsync(string hash, CancellationToken ct) => db.Set<DemoOrder>().SingleOrDefaultAsync(x => x.GuestHash == hash, ct);
    public void Add(DemoSession session) => db.Add(session);
    public void Add(DemoOrder order) => db.Add(order);
    public void Remove(DemoSession session) => db.Remove(session);
}
