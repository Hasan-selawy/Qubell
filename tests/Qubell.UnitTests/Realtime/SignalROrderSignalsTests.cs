using Microsoft.AspNetCore.SignalR;
using NSubstitute;
using Qubell.API.Hubs;
using Qubell.API.Services;
using Xunit;

namespace Qubell.UnitTests.Realtime;

public sealed class SignalROrderSignalsTests
{
    [Fact]
    public async Task Changed_sends_to_branch_and_order_groups_only()
    {
        var ct = TestContext.Current.CancellationToken;
        var clients = Substitute.For<IHubClients<IOrdersHubClient>>();
        var branch = Substitute.For<IOrdersHubClient>();
        var order = Substitute.For<IOrdersHubClient>();
        var other = Substitute.For<IOrdersHubClient>();
        var hub = Substitute.For<IHubContext<OrdersHub, IOrdersHubClient>>();
        hub.Clients.Returns(clients);

        var restaurantId = Guid.CreateVersion7();
        var branchId = Guid.CreateVersion7();
        var otherBranchId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();

        clients.Group(HubGroups.Branch(branchId)).Returns(branch);
        clients.Group(HubGroups.Order(orderId)).Returns(order);
        clients.Group(HubGroups.Branch(otherBranchId)).Returns(other);

        var signals = new SignalROrderSignals(hub);
        await signals.ChangedAsync(restaurantId, branchId, orderId, 4, ct);

        await branch.Received(1).Changed(orderId, 4);
        await order.Received(1).Changed(orderId, 4);
        await other.DidNotReceiveWithAnyArgs().Changed(default, default);
    }
}
