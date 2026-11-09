using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Guests;

public sealed class GuestServiceTests
{
    [Fact]
    public async Task Malformed_token_is_404_without_database_lookup()
    {
        var ct = TestContext.Current.CancellationToken; var links = Substitute.For<IGuestLinkRepository>(); var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(Guid.NewGuid());
        var service = new GuestService(links, Substitute.For<IRestaurantRepository>(), Substitute.For<IBranchRepository>(), tenant, new FakeTimeProvider(), Substitute.For<IOrderRepository>());
        (await service.GetAsync("bad", ct)).ErrorType.ShouldBe(ErrorType.NotFound);
        await links.DidNotReceive().ResolveAsync(Arg.Any<Guid>(), Arg.Any<byte[]>(), Arg.Any<DateTimeOffset>(), ct);
    }
    [Theory]
    [InlineData(Qubell.Infrastructure.Models.Enums.OrderStatus.Preparing, 3)]
    [InlineData(Qubell.Infrastructure.Models.Enums.OrderStatus.Ready, null)]
    [InlineData(Qubell.Infrastructure.Models.Enums.OrderStatus.Collected, null)]
    public async Task Queue_count_is_scoped_and_only_returned_while_preparing(Qubell.Infrastructure.Models.Enums.OrderStatus status, int? expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var rid = Guid.NewGuid(); var bid = Guid.NewGuid();
        var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(rid);
        var links = Substitute.For<IGuestLinkRepository>(); var restaurants = Substitute.For<IRestaurantRepository>();
        var branches = Substitute.For<IBranchRepository>(); var orders = Substitute.For<IOrderRepository>();
        var clock = new FakeTimeProvider();
        links.ResolveAsync(rid, Arg.Any<byte[]>(), clock.GetUtcNow(), ct).Returns(new Qubell.Infrastructure.Models.GuestLink { Order = new() { RestaurantId = rid, BranchId = bid, QueueSequence = 9, Status = status } });
        restaurants.FindAsync(rid, false, ct).Returns(new Qubell.Infrastructure.Models.Restaurant { Id = rid });
        branches.FindAsync(rid, bid, false, ct).Returns(new Qubell.Infrastructure.Models.Branch { Id = bid, RestaurantId = rid });
        orders.CountPreparingBeforeAsync(rid, bid, 9, ct).Returns(3);
        var result = await new GuestService(links, restaurants, branches, tenant, clock, orders).GetAsync(new string('a', 64), ct);
        result.Data!.OrdersAhead.ShouldBe(expected);
        if (expected is null) await orders.DidNotReceive().CountPreparingBeforeAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<long>(), ct);
    }
}
