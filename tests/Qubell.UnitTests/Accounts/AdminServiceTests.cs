using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.ApiModels.AdminDtos;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Accounts;

public sealed class AdminServiceTests
{
    [Fact]
    public async Task Owner_cannot_provision_accounts()
    {
        var current = Substitute.For<ICurrentUser>(); current.Kind.Returns("Owner");
        var repo = Substitute.For<IAccountRepository>(); var uow = Substitute.For<IUnitOfWork>();
        var service = new AdminService(repo, uow, current, Substitute.For<ICurrentTenant>(), new PasswordHasher<AppUser>(), new CreateOwnerRequestValidator(), new PasswordRequestValidator(), new FakeTimeProvider());
        (await service.CreateOwnerAsync(new("login", "Owner", "GoodPassword123!"), CancellationToken.None)).ErrorType.ShouldBe(ErrorType.Forbidden);
        await uow.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
    [Fact] public async Task Short_password_fails_validation() => (await new PasswordRequestValidator().ValidateAsync(new PasswordRequest("short"), TestContext.Current.CancellationToken)).IsValid.ShouldBeFalse();
}
