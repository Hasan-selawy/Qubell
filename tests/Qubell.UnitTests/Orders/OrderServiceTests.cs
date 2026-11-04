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
    [InlineData(179, true)]
    [InlineData(180, false)]
    [InlineData(181, false)]
    public async Task Undo_collection_has_exact_180_second_window(int seconds, bool allowed)
    {
        var ct = TestContext.Current.CancellationToken; var rid = Guid.NewGuid(); var bid = Guid.NewGuid(); var id = Guid.NewGuid();
        var clock = new FakeTimeProvider(); var collected = clock.GetUtcNow(); clock.Advance(TimeSpan.FromSeconds(seconds));
        var repo = Substitute.For<IOrderRepository>(); var uow = Substitute.For<IUnitOfWork>(); var signals = Substitute.For<IOrderSignals>();
        var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Branch"); user.BranchId.Returns(bid); var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(rid);
        repo.LockCounterAsync(rid, bid, ct).Returns(new BranchCounter { BranchId = bid });
        repo.FindAsync(rid, bid, id, ct).Returns(new Order { Id = id, RestaurantId = rid, BranchId = bid, Number = 1, Status = OrderStatus.Collected, ReadyAt = collected, CollectedAt = collected });
        var service = new OrderService(repo, Substitute.For<IRestaurantRepository>(), uow, tenant, user, new CreateOrderRequestValidator(), new OrderChangeRequestValidator(), new ResetRunRequestValidator(), Options.Create(new AppOptions()), Substitute.For<IQrRenderer>(), signals, clock);
        var result = await service.ChangeAsync(id, "undo-collect", new OrderChangeRequest(0), ct); result.IsSuccess.ShouldBe(allowed);
        if (allowed) { await uow.Received(1).CommitAsync(ct); await signals.Received(1).ChangedAsync(rid, bid, id, 1, ct); } else { result.ErrorType.ShouldBe(ErrorType.Conflict); await uow.DidNotReceive().CommitAsync(ct); }
    }
}
