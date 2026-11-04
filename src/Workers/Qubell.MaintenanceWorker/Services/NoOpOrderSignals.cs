using Qubell.Application.Services.Abstractions;

namespace Qubell.MaintenanceWorker.Services;

public sealed class NoOpOrderSignals : IOrderSignals
{
    public Task ChangedAsync(Guid restaurantId, Guid branchId, Guid orderId, long revision, CancellationToken ct) => Task.CompletedTask;
}
