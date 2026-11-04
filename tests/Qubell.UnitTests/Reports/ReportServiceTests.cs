using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Qubell.Application.ApiModels.ReportDtos;
using Qubell.Application.Services;
using Qubell.Application.Services.Abstractions;
using Qubell.Application.Validators;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Reports;

public sealed class ReportServiceTests
{
    [Fact]
    public async Task Branch_cannot_read_reports()
    {
        var ct = TestContext.Current.CancellationToken; var user = Substitute.For<ICurrentUser>(); user.Kind.Returns("Branch"); var repo = Substitute.For<IReportRepository>();
        var service = new ReportService(repo, Substitute.For<IRestaurantRepository>(), Substitute.For<IBranchRepository>(), Substitute.For<IAccountRepository>(), Substitute.For<ICurrentTenant>(), user, new ReportRequestValidator(), new FakeTimeProvider());
        (await service.GetAsync(new ReportRequest(), ct)).ErrorType.ShouldBe(ErrorType.Forbidden);
        await repo.DidNotReceive().AggregateAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), ct);
    }
}
