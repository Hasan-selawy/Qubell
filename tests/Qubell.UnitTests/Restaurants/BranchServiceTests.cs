using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;

namespace Qubell.UnitTests.Restaurants;

public sealed class BranchServiceTests
{
    [Theory]
    [InlineData("https://example.com/profile", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("https://user@example.com/", false)]
    [InlineData("http://example.com/", false)]
    [InlineData("javascript:alert(1)", false)]
    public void Social_link_is_optional_and_https_only(string? url, bool valid)
    {
        new ReviewUrlRequestValidator().Validate(new Qubell.Application.ApiModels.BranchDtos.ReviewUrlRequest(null, url))
            .IsValid.ShouldBe(valid);
    }

    [Theory]
    [InlineData("Abcd12!x", true)]
    [InlineData("Abcd12!", false)]
    [InlineData("Abcd1234", false)]
    public void Staff_password_minimum_preserves_complexity(string password, bool valid)
    {
        new PasswordValueValidator().Validate(password).IsValid.ShouldBe(valid);
    }

    [Fact]
    public async Task Archive_checks_30_second_undo_window()
    {
        var ct = TestContext.Current.CancellationToken;
        var rid = Guid.NewGuid();
        var bid = Guid.NewGuid();
        var clock = new FakeTimeProvider();
        var expectedCutoff = clock.GetUtcNow().AddSeconds(-30);
        var branches = Substitute.For<IBranchRepository>();
        var accounts = Substitute.For<IAccountRepository>();
        var uow = Substitute.For<IUnitOfWork>();
        var user = Substitute.For<ICurrentUser>();
        user.Kind.Returns("Admin");
        user.UserId.Returns(Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.IsAdminHost.Returns(true);
        var branch = new Branch { Id = bid, RestaurantId = rid, Name = "Main" };
        branches.FindAsync(rid, bid, true, ct).Returns(branch);
        branches.HasBlockersAsync(rid, bid, expectedCutoff, ct).Returns(true, false);
        var service = new BranchService(branches, Substitute.For<IRestaurantRepository>(), accounts, uow, user, tenant,
            Substitute.For<IPasswordHasher<AppUser>>(), new BranchRequestValidator(), new PasswordRequestValidator(), new ReviewUrlRequestValidator(), clock);

        var blocked = await service.ArchiveAsync(rid, bid, true, ct);
        blocked.IsSuccess.ShouldBeFalse();
        blocked.Error!.Code.ShouldBe("branch.archive_blocked");
        await uow.Received(1).RollbackAsync(ct);

        var archived = await service.ArchiveAsync(rid, bid, true, ct);
        archived.IsSuccess.ShouldBeTrue();
        archived.Data!.Archived.ShouldBeTrue();
        await uow.Received(1).CommitAsync(ct);
    }
}
