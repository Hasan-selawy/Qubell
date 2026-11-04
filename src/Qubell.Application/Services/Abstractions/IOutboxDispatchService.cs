namespace Qubell.Application.Services.Abstractions;

public interface IOutboxDispatchService
{
    /// <summary>Claims and processes due outbox rows until none remain or <paramref name="maxItems"/> is reached.</summary>
    Task<int> ProcessDueAsync(int maxItems, CancellationToken ct);
}
