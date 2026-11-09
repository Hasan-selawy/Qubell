using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.ApiModels.AuthDtos;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Accounts;

public sealed class AuthServiceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Admin_email_password_creates_a_valid_session_regardless_of_old_enrollment(bool previouslyEnrolled)
    {
        var ct = TestContext.Current.CancellationToken;
        var accounts = Substitute.For<IAccountRepository>();
        var tenant = Substitute.For<ICurrentTenant>(); tenant.IsAdminHost.Returns(true);
        var cookies = Substitute.For<ICookieSession>(); var clock = new FakeTimeProvider();
        var passwords = new PasswordHasher<AppUser>();
        var user = new AppUser { Id = Guid.NewGuid(), Kind = AccountKind.Admin, TwoFactorEnabled = previouslyEnrolled };
        user.PasswordHash = passwords.HashPassword(user, "GoodPassword123!");
        accounts.FindAsync("ADMIN@EXAMPLE.TEST", ct).Returns(user); accounts.FindAsync(user.Id, ct).Returns(user);
        UserSession? issued = null;
        accounts.When(x => x.AddSession(Arg.Any<UserSession>())).Do(x => issued = x.Arg<UserSession>());
        var service = new AuthService(accounts, Substitute.For<IUnitOfWork>(), tenant, Substitute.For<ICurrentUser>(), cookies,
            passwords, new LoginRequestValidator(), clock, Substitute.For<IRestaurantRepository>());

        (await service.LoginAsync(new LoginRequest("admin@example.test", "wrong-password"), ct)).ErrorType.ShouldBe(ErrorType.Unauthenticated);
        await cookies.DidNotReceiveWithAnyArgs().SignInAsync(default, default, ct);
        var result = await service.LoginAsync(new LoginRequest("admin@example.test", "GoodPassword123!"), ct);
        result.IsSuccess.ShouldBeTrue(); result.Data!.RequiresTwoFactor.ShouldBeFalse(); result.Data.Account!.Kind.ShouldBe("Admin");
        issued.ShouldNotBeNull(); issued.ExpiresAt.ShouldBe(clock.GetUtcNow().AddHours(8));
        await cookies.Received(1).SignInAsync(issued.Id, issued.ExpiresAt, ct);
        accounts.SessionAsync(issued.Id, ct).Returns(issued);
        (await service.ValidateSessionAsync(issued.Id, ct)).ShouldNotBeNull();
        tenant.IsAdminHost.Returns(false);
        (await service.ValidateSessionAsync(issued.Id, ct)).ShouldBeNull();
    }

    [Fact]
    public async Task Admin_host_still_rejects_other_roles_and_disabled_or_locked_accounts()
    {
        var ct = TestContext.Current.CancellationToken; var accounts = Substitute.For<IAccountRepository>();
        var tenant = Substitute.For<ICurrentTenant>(); tenant.IsAdminHost.Returns(true);
        var cookies = Substitute.For<ICookieSession>(); var clock = new FakeTimeProvider(); var passwords = new PasswordHasher<AppUser>();
        var user = new AppUser { Id = Guid.NewGuid(), Kind = AccountKind.Owner };
        user.PasswordHash = passwords.HashPassword(user, "GoodPassword123!"); accounts.FindAsync("OWNER", ct).Returns(user);
        var service = new AuthService(accounts, Substitute.For<IUnitOfWork>(), tenant, Substitute.For<ICurrentUser>(), cookies,
            passwords, new LoginRequestValidator(), clock, Substitute.For<IRestaurantRepository>());
        var request = new LoginRequest("owner", "GoodPassword123!");
        (await service.LoginAsync(request, ct)).ErrorType.ShouldBe(ErrorType.Unauthenticated);
        user.Kind = AccountKind.Admin; user.DisabledAt = clock.GetUtcNow();
        (await service.LoginAsync(request, ct)).ErrorType.ShouldBe(ErrorType.Unauthenticated);
        user.DisabledAt = null; user.LockoutEnd = clock.GetUtcNow().AddMinutes(15);
        (await service.LoginAsync(request, ct)).ErrorType.ShouldBe(ErrorType.Unauthenticated);
        await cookies.DidNotReceiveWithAnyArgs().SignInAsync(default, default, ct);
    }
}
