using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Options;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Integrations.Qr.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Orders;

public sealed class OrderServiceTests
{
    [Theory]
    [InlineData(1, false, false, null)]
    [InlineData(1, false, true, null)]
    [InlineData(2, false, false, "order.stale_run")]
    [InlineData(1, true, false, "order.manual_numbering")]
    public async Task Set_next_number_validates_run_and_mode_and_respects_reservations(
        long expectedRun, bool manual, bool reserved, string? errorCode)
    {
        var ct = TestContext.Current.CancellationToken;
        var rid = Guid.NewGuid();
        var bid = Guid.NewGuid();
        var repo = Substitute.For<IOrderRepository>();
        var restaurants = Substitute.For<IRestaurantRepository>();
        var accounts = Substitute.For<IAccountRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var user = Substitute.For<ICurrentUser>();
        user.Kind.Returns("Branch");
        user.BranchId.Returns(bid);
        user.UserId.Returns(Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.RestaurantId.Returns(rid);
        var counter = new BranchCounter { BranchId = bid, LastNumber = reserved ? 90 : 10 };
        var previousNumber = counter.LastNumber;
        repo.LockCounterAsync(rid, bid, ct).Returns(counter);
        repo.ReservedAsync(rid, bid, 1, 77, null, ct).Returns(reserved);
        restaurants.FindAsync(rid, false, ct).Returns(new Restaurant
        {
            Id = rid,
            Slug = "test",
            OrderNumberingMode = manual ? OrderNumberingMode.Manual : OrderNumberingMode.Auto,
        });
        var service = new OrderService(repo, restaurants, accounts, uow, tenant, user, new CreateOrderRequestValidator(),
            new OrderChangeRequestValidator(), new ResetRunRequestValidator(), new SetNextNumberRequestValidator(),
            Options.Create(new AppOptions()), Substitute.For<IQrRenderer>(), Substitute.For<IOrderSignals>(), new FakeTimeProvider());

        var result = await service.SetNextNumberAsync(new SetNextNumberRequest(expectedRun, 77), ct);

        if (errorCode is not null)
        {
            result.Error!.Code.ShouldBe(errorCode);
            result.ErrorType.ShouldBe(manual ? ErrorType.Validation : ErrorType.Conflict);
            counter.LastNumber.ShouldBe(previousNumber);
            await uow.Received(1).RollbackAsync(ct);
            await uow.DidNotReceive().CommitAsync(ct);
            accounts.DidNotReceive().Audit(Arg.Any<AdminAuditLog>());
            return;
        }

        result.Data!.NextNumber.ShouldBe(77);
        counter.LastNumber.ShouldBe(76);
        counter.QueueRevision.ShouldBe(1);
        accounts.Received(1).Audit(Arg.Is<AdminAuditLog>(audit => audit.EntityId == bid));
        var created = await service.CreateAsync(new CreateOrderRequest(null), Guid.NewGuid(), ct);
        created.Data!.Order.Number.ShouldBe(reserved ? 78 : 77);
    }

    [Theory]
    [InlineData(29, true)]
    [InlineData(30, false)]
    [InlineData(31, false)]
    public async Task Undo_collection_has_exact_30_second_window(int seconds, bool allowed)
    {
        var ct = TestContext.Current.CancellationToken; var rid = Guid.NewGuid(); var bid = Guid.NewGuid(); var id = Guid.NewGuid();
        var clock = new FakeTimeProvider(); var collected = clock.GetUtcNow(); clock.Advance(TimeSpan.FromSeconds(seconds));
        var repo = Substitute.For<IOrderRepository>(); var uow = Substitute.For<IUnitOfWork>(); var signals = Substitute.For<IOrderSignals>();
        var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Branch"); user.BranchId.Returns(bid); var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(rid);
        repo.LockCounterAsync(rid, bid, ct).Returns(new BranchCounter { BranchId = bid });
        repo.FindAsync(rid, bid, id, ct).Returns(new Order { Id = id, RestaurantId = rid, BranchId = bid, Number = 1, Status = OrderStatus.Collected, ReadyAt = collected, CollectedAt = collected });
        var service = new OrderService(repo, Substitute.For<IRestaurantRepository>(), Substitute.For<IAccountRepository>(), uow, tenant, user, new CreateOrderRequestValidator(), new OrderChangeRequestValidator(), new ResetRunRequestValidator(), new SetNextNumberRequestValidator(), Options.Create(new AppOptions()), Substitute.For<IQrRenderer>(), signals, clock);
        var result = await service.ChangeAsync(id, "undo-collect", new OrderChangeRequest(0), ct); result.IsSuccess.ShouldBe(allowed);
        if (allowed) { await uow.Received(1).CommitAsync(ct); await signals.Received(1).ChangedAsync(rid, bid, id, 1, ct); } else { result.ErrorType.ShouldBe(ErrorType.Conflict); await uow.DidNotReceive().CommitAsync(ct); }
    }

    [Fact]
    public async Task Reset_uses_30_second_undo_cutoff()
    {
        var ct = TestContext.Current.CancellationToken;
        var rid = Guid.NewGuid();
        var bid = Guid.NewGuid();
        var clock = new FakeTimeProvider();
        var now = clock.GetUtcNow();
        var expectedCutoff = now.AddSeconds(-30);
        var repo = Substitute.For<IOrderRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var user = Substitute.For<ICurrentUser>();
        user.Kind.Returns("Branch");
        user.BranchId.Returns(bid);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.RestaurantId.Returns(rid);
        var counter = new BranchCounter { BranchId = bid, Run = 1, LastNumber = 5 };
        repo.LockCounterAsync(rid, bid, ct).Returns(counter);
        repo.BlockersAsync(rid, bid, expectedCutoff, ct).Returns(true, false);
        var service = new OrderService(repo, Substitute.For<IRestaurantRepository>(), Substitute.For<IAccountRepository>(), uow, tenant, user,
            new CreateOrderRequestValidator(), new OrderChangeRequestValidator(), new ResetRunRequestValidator(), new SetNextNumberRequestValidator(),
            Options.Create(new AppOptions()), Substitute.For<IQrRenderer>(), Substitute.For<IOrderSignals>(), clock);

        var blocked = await service.ResetAsync(new ResetRunRequest(1), ct);
        blocked.IsSuccess.ShouldBeFalse();
        blocked.Error!.Code.ShouldBe("order.reset_blocked");

        var allowed = await service.ResetAsync(new ResetRunRequest(1), ct);
        allowed.IsSuccess.ShouldBeTrue();
        allowed.Data!.Run.ShouldBe(2);
    }
}
