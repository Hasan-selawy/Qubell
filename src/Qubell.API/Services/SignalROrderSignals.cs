using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Services;
// Phase 4 supplies the SignalR implementation. Keep the after-commit boundary now.
public sealed class SignalROrderSignals : IOrderSignals
{
    public Task ChangedAsync(Guid restaurantId, Guid branchId, Guid orderId, long revision, CancellationToken ct) => Task.CompletedTask;
}
