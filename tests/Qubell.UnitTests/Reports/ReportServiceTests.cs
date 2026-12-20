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
        await repo.DidNotReceive().AggregateAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<string>(),
            Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), ct);
    }

    [Theory]
    [InlineData(null, "2026-05-01", false)]
    [InlineData("2026-05-02", "2026-05-01", false)]
    [InlineData("2026-01-01", "2026-04-01", false)]
    [InlineData("2026-01-01", "2026-03-31", true)]
    public void Custom_period_requires_an_ordered_range_of_at_most_90_days(string? from, string to, bool valid)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var request = new ReportRequest("Custom", FromDate: from is null ? null : DateOnly.Parse(from, culture), ToDate: DateOnly.Parse(to, culture));
        new ReportRequestValidator().Validate(request).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Rates_use_all_created_orders_and_are_undefined_at_zero()
    {
        new ReportMetrics(0, 0, 0, 0, null, null, null, null).CompletionRate.ShouldBeNull();
        var metrics = new ReportMetrics(4, 2, 1, 1, null, null, null, null);
        metrics.CompletionRate.ShouldBe(0.5);
        metrics.CancellationRate.ShouldBe(0.25);
    }
}
