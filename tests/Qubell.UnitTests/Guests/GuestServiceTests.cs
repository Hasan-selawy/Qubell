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
        var service = new GuestService(links, Substitute.For<IRestaurantRepository>(), Substitute.For<IBranchRepository>(), tenant, new FakeTimeProvider());
        (await service.GetAsync("bad", ct)).ErrorType.ShouldBe(ErrorType.NotFound);
        await links.DidNotReceive().ResolveAsync(Arg.Any<Guid>(), Arg.Any<byte[]>(), Arg.Any<DateTimeOffset>(), ct);
    }
}
