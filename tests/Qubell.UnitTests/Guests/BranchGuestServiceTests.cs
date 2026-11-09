using Microsoft.Extensions.Options;
using NSubstitute;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Options;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Integrations.Qr.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Guests;

public sealed class BranchGuestServiceTests
{
    [Fact]
    public async Task Lookup_rejects_invalid_input_before_claim_or_throttle()
    {
        var ct = TestContext.Current.CancellationToken;
        var accounts = Substitute.For<IAccountRepository>(); var uow = Substitute.For<IUnitOfWork>();
        var service = Create(accounts: accounts, uow: uow);
        (await service.LookupAsync(new(Guid.NewGuid(), "0"), ct)).ErrorType.ShouldBe(ErrorType.Validation);
        await uow.DidNotReceive().BeginAsync(ct);
    }
    [Fact]
    public async Task Guest_branch_info_is_scoped_to_tenant_and_requires_unarchived_branch()
    {
        var ct = TestContext.Current.CancellationToken; var rid = Guid.NewGuid(); var bid = Guid.NewGuid();
        var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(rid);
        var branches = Substitute.For<IBranchRepository>(); var restaurants = Substitute.For<IRestaurantRepository>();
        branches.FindAsync(rid, bid, false, ct).Returns(new Branch { Id = bid, RestaurantId = rid, Name = "Branch" });
        restaurants.FindAsync(rid, false, ct).Returns(new Restaurant { Id = rid, Name = "Restaurant" });
        var service = Create(tenant, branches, restaurants);
        (await service.GetAsync(bid, ct)).Data!.BranchName.ShouldBe("Branch");
        (await service.GetAsync(Guid.NewGuid(), ct)).ErrorType.ShouldBe(ErrorType.NotFound);
    }
    [Fact]
    public async Task Owner_QR_uses_public_https_port_and_denies_another_restaurant()
    {
        var ct = TestContext.Current.CancellationToken; var rid = Guid.NewGuid(); var bid = Guid.NewGuid(); var uid = Guid.NewGuid();
        var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(rid);
        var current = Substitute.For<ICurrentUser>(); current.Kind.Returns("Owner"); current.UserId.Returns(uid);
        var accounts = Substitute.For<IAccountRepository>(); accounts.BelongsAsync(uid, rid, ct).Returns(true);
        var branches = Substitute.For<IBranchRepository>(); branches.FindAsync(rid, bid, false, ct).Returns(new Branch { Id = bid, RestaurantId = rid });
        var restaurants = Substitute.For<IRestaurantRepository>(); restaurants.FindAsync(rid, false, ct).Returns(new Restaurant { Id = rid, Slug = "aaa" });
        var service = Create(tenant, branches, restaurants, accounts, current: current);
        (await service.QrAsync(new(rid, bid), ct)).Data!.GuestUrl.ShouldBe($"https://aaa.qubell.localhost:3443/b/{bid}");
        (await service.QrAsync(new(Guid.NewGuid(), bid), ct)).ErrorType.ShouldBe(ErrorType.NotFound);
    }
    [Fact]
    public async Task Listing_branches_requires_admin_and_valid_restaurant()
    {
        var ct = TestContext.Current.CancellationToken; var rid = Guid.NewGuid();
        var tenant = Substitute.For<ICurrentTenant>(); tenant.IsAdminHost.Returns(true);
        var current = Substitute.For<ICurrentUser>(); current.Kind.Returns("Admin");
        var branches = Substitute.For<IBranchRepository>(); branches.ListAsync(rid, ct, true).Returns(new List<Branch>());
        var service = Create(tenant, branches, current: current);
        (await service.ListAsync(Guid.Empty, ct)).ErrorType.ShouldBe(ErrorType.Validation);
        (await service.ListAsync(rid, ct)).Data.ShouldNotBeNull();
        current.Kind.Returns("Owner");
        (await service.ListAsync(rid, ct)).ErrorType.ShouldBe(ErrorType.NotFound);
    }
    private static BranchGuestService Create(ICurrentTenant? tenant = null, IBranchRepository? branches = null, IRestaurantRepository? restaurants = null, IAccountRepository? accounts = null, IUnitOfWork? uow = null, ICurrentUser? current = null) =>
        new(branches ?? Substitute.For<IBranchRepository>(), restaurants ?? Substitute.For<IRestaurantRepository>(), Substitute.For<IOrderRepository>(), accounts ?? Substitute.For<IAccountRepository>(), uow ?? Substitute.For<IUnitOfWork>(), tenant ?? Substitute.For<ICurrentTenant>(), current ?? Substitute.For<ICurrentUser>(), new BranchLookupRequestValidator(), new BranchAccessRequestValidator(), Options.Create(new AppOptions { RootDomain = "qubell.localhost", PublicHttpsPort = 3443 }), Substitute.For<IQrRenderer>(), TimeProvider.System);
}
