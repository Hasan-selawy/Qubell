using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Integrations.Images.Abstractions;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Infrastructure.UnitOfWork.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Restaurants;

public sealed class RestaurantServiceTests
{
    [Fact]
    public async Task Owner_must_belong_to_current_restaurant()
    {
        var ct = TestContext.Current.CancellationToken; var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Owner"); user.UserId.Returns(Guid.NewGuid());
        var tenant = Substitute.For<ICurrentTenant>(); tenant.RestaurantId.Returns(Guid.NewGuid()); var uow = Substitute.For<IUnitOfWork>();
        var service = new RestaurantService(Substitute.For<IRestaurantRepository>(), Substitute.For<IAccountRepository>(), user, tenant, uow, Substitute.For<IServiceProvider>(), Substitute.For<IImageNormalizer>(), new FakeTimeProvider());
        (await service.GetAsync(ct)).ErrorType.ShouldBe(ErrorType.Forbidden); await uow.DidNotReceive().CommitAsync(ct);
    }
}
