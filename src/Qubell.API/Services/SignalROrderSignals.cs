using Microsoft.AspNetCore.SignalR;
using Qubell.API.Hubs;
using Qubell.Application.Services.Abstractions;

namespace Qubell.API.Services;

public sealed class SignalROrderSignals(IHubContext<OrdersHub, IOrdersHubClient> hub) : IOrderSignals
{
    public Task ChangedAsync(Guid restaurantId, Guid branchId, Guid orderId, long revision, CancellationToken ct) =>
        Task.WhenAll(
            hub.Clients.Group(HubGroups.Branch(branchId)).Changed(orderId, revision),
            hub.Clients.Group(HubGroups.Restaurant(restaurantId)).Changed(orderId, revision),
            hub.Clients.Group(HubGroups.Order(orderId)).Changed(orderId, revision),
            hub.Clients.Group(HubGroups.BranchQueue(branchId)).QueueChanged());
}
