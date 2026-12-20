using System.Security.Claims;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;
using Qubell.API.Hubs;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;

namespace Qubell.UnitTests.Realtime;

public sealed class OrdersHubTests
{
    [Fact]
    public async Task FollowOrder_valid_token_joins_order_group()
    {
        var orderId = Guid.CreateVersion7();
        var guests = Substitute.For<IGuestService>();
        guests.GetAsync("token", Arg.Any<CancellationToken>())
            .Returns(ServiceResult<GuestResponse>.Success(new(orderId, 1, "PREPARING", 0, "A", null)));

        var hub = CreateHub(guests, out var groups, out var context);
        (await hub.FollowOrder("token")).ShouldBeTrue();
        context.Aborted.ShouldBeFalse();
        groups.Added.ShouldContain((context.ConnectionId, HubGroups.Order(orderId)));
    }

    [Fact]
    public async Task FollowOrder_invalid_token_stays_out_of_groups()
    {
        var guests = Substitute.For<IGuestService>();
        guests.GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ServiceResult<GuestResponse>.Fail(ErrorType.NotFound, "guest.not_found", "Not found."));

        var hub = CreateHub(guests, out var groups, out var context);
        (await hub.FollowOrder("bad")).ShouldBeFalse();
        context.Aborted.ShouldBeFalse();
        groups.Added.ShouldBeEmpty();
    }

    [Fact]
    public async Task FollowOrder_second_call_aborts()
    {
        var orderId = Guid.CreateVersion7();
        var guests = Substitute.For<IGuestService>();
        guests.GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ServiceResult<GuestResponse>.Success(new(orderId, 1, "PREPARING", 0, "A", null)));

        var hub = CreateHub(guests, out _, out var context);
        (await hub.FollowOrder("token")).ShouldBeTrue();
        (await hub.FollowOrder("token")).ShouldBeFalse();
        context.Aborted.ShouldBeTrue();
    }

    [Fact]
    public async Task FollowOrder_with_branch_id_joins_order_and_branch_queue_groups()
    {
        var orderId = Guid.CreateVersion7();
        var branchId = Guid.CreateVersion7();
        var guests = Substitute.For<IGuestService>();
        guests.GetAsync("token", Arg.Any<CancellationToken>())
            .Returns(ServiceResult<GuestResponse>.Success(new(orderId, 1, "PREPARING", 0, "A", null, BranchId: branchId)));

        var hub = CreateHub(guests, out var groups, out var context);
        (await hub.FollowOrder("token")).ShouldBeTrue();
        context.Aborted.ShouldBeFalse();
        groups.Added.ShouldContain((context.ConnectionId, HubGroups.Order(orderId)));
        groups.Added.ShouldContain((context.ConnectionId, HubGroups.BranchQueue(branchId)));
    }

    [Fact]
    public async Task JoinBranch_with_branch_claim_joins_branch_group()
    {
        var branchId = Guid.CreateVersion7();
        var hub = CreateHub(Substitute.For<IGuestService>(), out var groups, out var context, branchId);
        (await hub.JoinBranch()).ShouldBeTrue();
        groups.Added.ShouldContain((context.ConnectionId, HubGroups.Branch(branchId)));
    }

    [Fact]
    public async Task JoinRestaurant_with_restaurant_claim_joins_restaurant_group()
    {
        var restaurantId = Guid.CreateVersion7();
        var hub = CreateHub(Substitute.For<IGuestService>(), out var groups, out var context, restaurantId: restaurantId);
        (await hub.JoinRestaurant()).ShouldBeTrue();
        groups.Added.ShouldContain((context.ConnectionId, HubGroups.Restaurant(restaurantId)));
    }

    [Fact]
    public async Task JoinRestaurant_second_call_aborts()
    {
        var restaurantId = Guid.CreateVersion7();
        var hub = CreateHub(Substitute.For<IGuestService>(), out _, out var context, restaurantId: restaurantId);
        (await hub.JoinRestaurant()).ShouldBeTrue();
        (await hub.JoinRestaurant()).ShouldBeFalse();
        context.Aborted.ShouldBeTrue();
    }

    private static OrdersHub CreateHub(IGuestService guests, out FakeGroupManager groups, out FakeHubCallerContext context, Guid? branchId = null, Guid? restaurantId = null)
    {
        var hub = new OrdersHub(guests)
        {
            Context = context = new FakeHubCallerContext(branchId, restaurantId),
            Groups = groups = new FakeGroupManager(),
        };
        return hub;
    }

    private sealed class FakeHubCallerContext(Guid? branchId, Guid? restaurantId) : HubCallerContext
    {
        private readonly Dictionary<object, object?> _items = [];
        private readonly ClaimsPrincipal _user = branchId is { } id
            ? new(new ClaimsIdentity([new Claim("branch_id", id.ToString()), new Claim(ClaimTypes.Role, "Branch")], "test"))
            : restaurantId is { } rid
                ? new(new ClaimsIdentity([new Claim("restaurant_id", rid.ToString()), new Claim(ClaimTypes.Role, "Owner")], "test"))
                : new(new ClaimsIdentity());

        public bool Aborted { get; private set; }
        public override string ConnectionId { get; } = Guid.NewGuid().ToString("N");
        public override string? UserIdentifier => null;
        public override ClaimsPrincipal? User => _user;
        public override IDictionary<object, object?> Items => _items;
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort() => Aborted = true;
    }

    private sealed class FakeGroupManager : IGroupManager
    {
        public List<(string ConnectionId, string GroupName)> Added { get; } = [];
        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            Added.Add((connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
