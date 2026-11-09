using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Options;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Orders;

public sealed class DemoServiceTests
{
    [Theory]
    [InlineData(179, true)]
    [InlineData(180, false)]
    [InlineData(181, false)]
    public async Task Collection_undo_boundary(int seconds, bool allowed)
    {
        var ct = TestContext.Current.CancellationToken; var clock = new FakeTimeProvider(); var collected = clock.GetUtcNow(); clock.Advance(TimeSpan.FromSeconds(seconds));
        var repo = Substitute.For<IDemoRepository>(); var context = Substitute.For<IDemoContext>(); context.IsPublicHost.Returns(true); context.Token.Returns(new string('a', 64));
        var session = new DemoSession { Id = Guid.NewGuid(), ExpiresAt = clock.GetUtcNow().AddMinutes(30) };
        repo.SessionAsync(Arg.Any<string>(), ct).Returns(session); repo.BudgetAsync(Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), ct).Returns(true);
        var order = new DemoOrder { Id = Guid.NewGuid(), SessionId = session.Id, Number = 1, Status = "COLLECTED", CollectedAt = collected }; repo.OrdersAsync(session.Id, ct).Returns(new List<DemoOrder> { order });
        var service = new DemoService(repo, Substitute.For<IUnitOfWork>(), context, clock, Options.Create(new AppOptions { PublicHttpsPort = 3443 }), new DemoOrderRequestValidator(), new OrderChangeRequestValidator(), Substitute.For<Qubell.Infrastructure.Integrations.Qr.Abstractions.IQrRenderer>());
        (await service.ChangeAsync(order.Id, "undo-collect", new(1), ct)).IsSuccess.ShouldBe(allowed);
        (await service.QrAsync(order.Id, ct)).IsSuccess.ShouldBeTrue();
        (await service.QrAsync(Guid.NewGuid(), ct)).ErrorType.ShouldBe(ErrorType.NotFound);
        var list = await service.ListAsync(ct); list.Data![0].GuestUrl.ShouldStartWith("https://qubell.store:3443/demo/o/");
        session.ExpiresAt = clock.GetUtcNow(); (await service.ListAsync(ct)).ErrorType.ShouldBe(ErrorType.Unauthenticated); context.Received().Clear();
        (await service.CreateAsync(new(0, Guid.Empty), ct)).ErrorType.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task Start_reuses_sessions_budgets_guest_projection_and_end_are_scoped()
    {
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(); var repo = Substitute.For<IDemoRepository>();
        var context = Substitute.For<IDemoContext>(); context.IsPublicHost.Returns(true); context.Address.Returns("loopback");
        var uow = Substitute.For<IUnitOfWork>();
        var service = new DemoService(repo, uow, context, clock, Options.Create(new AppOptions()), new DemoOrderRequestValidator(), new OrderChangeRequestValidator(), Substitute.For<Qubell.Infrastructure.Integrations.Qr.Abstractions.IQrRenderer>());
        (await service.StartAsync(ct)).ErrorType.ShouldBe(ErrorType.Throttled);
        repo.BudgetAsync(Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<int>(), ct).Returns(true);
        (await service.StartAsync(ct)).IsSuccess.ShouldBeTrue();
        context.Received().IssueCookie(Arg.Is<string>(x => x.Length == 64), clock.GetUtcNow().AddMinutes(30));
        context.Token.Returns(new string('a', 64));
        var session = new DemoSession { Id = Guid.NewGuid(), ExpiresAt = clock.GetUtcNow().AddMinutes(30) };
        repo.SessionAsync(Arg.Any<string>(), ct).Returns(session);
        (await service.StartAsync(ct)).IsSuccess.ShouldBeTrue();
        var order = new DemoOrder { Id = Guid.NewGuid(), SessionId = session.Id, Number = 142 };
        repo.GuestAsync(Arg.Any<string>(), ct).Returns(order); repo.SessionByIdAsync(session.Id, ct).Returns(session);
        repo.OrdersAsync(session.Id, ct).Returns(new List<DemoOrder> { order });
        var guest = await service.GuestAsync(new string('b', 64), ct); guest.Data!.Number.ShouldBe(142); guest.Data.VapidPublicKey.ShouldBeNull();
        session.ExpiresAt = clock.GetUtcNow(); (await service.GuestAsync(new string('b', 64), ct)).ErrorType.ShouldBe(ErrorType.NotFound);
        session.ExpiresAt = clock.GetUtcNow().AddMinutes(30);
        (await service.EndAsync(ct)).IsSuccess.ShouldBeTrue(); repo.Received().Remove(session); context.Received().Clear();
        context.IsPublicHost.Returns(false); (await service.StartAsync(ct)).ErrorType.ShouldBe(ErrorType.NotFound);
    }
}
