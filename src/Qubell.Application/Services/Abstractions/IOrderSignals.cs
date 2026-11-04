namespace Qubell.Application.Services.Abstractions;

public interface IOrderSignals
{
    Task ChangedAsync(Guid restaurantId, Guid branchId, Guid orderId, long revision, CancellationToken ct);
}
