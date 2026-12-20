using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Qubell.Application.ApiModels.ReportDtos;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Shared.Common;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class ReportApiTests(Database.PostgresAssemblyFixture postgres)
{
    [Theory]
    [InlineData("Today")]
    [InlineData("Last7Days")]
    [InlineData("Last30Days")]
    public async Task Aggregates_calendar_period_csv_and_tenant_scope(string period)
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct); using var owner = await app.ClientAsync("Owner", ct: ct);
        var now = TimeProvider.System.GetUtcNow();
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            var branch = await db.Branches.SingleAsync(b => b.Id == app.BranchId, ct); branch.Name = "=HYPERLINK(\"evil\")";
            for (var i = 1; i <= 3; i++) { db.Add(new Order { Id = Guid.CreateVersion7(), RestaurantId = app.RestaurantId, BranchId = app.BranchId, Number = i, QueueSequence = i, Status = OrderStatus.Collected, CreatedAt = now.AddMinutes(-20), ReadyAt = now.AddMinutes(-20 + i), CollectedAt = now.AddMinutes(-19 + i) }); }
            db.Add(new Order { Id = Guid.CreateVersion7(), RestaurantId = app.OtherRestaurantId, BranchId = app.OtherBranchId, Number = 1, QueueSequence = 9, CreatedAt = now }); await db.SaveChangesAsync(ct);
        }
        var response = await owner.GetAsync($"/api/v1/owner/reports?period={period}", ct); response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var report = (await response.Content.ReadFromJsonAsync<ResponseModel<ReportResponse>>(ct))!.Data!; report.Branches.Count.ShouldBe(1);
        var metrics = report.Branches.Single(); metrics.Created.ShouldBe(3); metrics.PrepareMedianSeconds.ShouldBe(120); metrics.PrepareAverageSeconds.ShouldBe(120); metrics.PickupAverageSeconds.ShouldBe(60);
        report.FromUtc.Offset.ShouldBe(TimeSpan.Zero); report.ToUtc.Offset.ShouldBe(TimeSpan.Zero);
        (await owner.GetAsync($"/api/v1/owner/reports?branchId={app.OtherBranchId}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.GetAsync($"/api/v1/owner/reports.csv?branchId={app.OtherBranchId}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var csv = await owner.GetAsync($"/api/v1/owner/reports.csv?period={period}", ct); csv.StatusCode.ShouldBe(HttpStatusCode.OK); csv.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
        (await csv.Content.ReadAsStringAsync(ct)).ShouldContain("\"'=HYPERLINK(\"\"evil\"\")\"");
    }

    [Fact]
    public async Task Custom_period_compares_local_days_and_respects_selected_branch()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var owner = await app.ClientAsync("Owner", ct: ct);
        var midnight = new DateTimeOffset(2026, 1, 9, 21, 0, 0, TimeSpan.Zero);
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            var second = Guid.CreateVersion7();
            db.Add(new Branch { Id = second, RestaurantId = app.RestaurantId, Name = "Second" });
            db.AddRange(
                new Order
                {
                    Id = Guid.CreateVersion7(),
                    RestaurantId = app.RestaurantId,
                    BranchId = app.BranchId,
                    Number = 1,
                    QueueSequence = 1,
                    CreatedAt = midnight.AddMinutes(-1)
                },
                new Order
                {
                    Id = Guid.CreateVersion7(),
                    RestaurantId = app.RestaurantId,
                    BranchId = app.BranchId,
                    Number = 2,
                    QueueSequence = 2,
                    CreatedAt = midnight,
                    Status = OrderStatus.Cancelled,
                    CancelledAt = midnight.AddMinutes(1)
                },
                new Order
                {
                    Id = Guid.CreateVersion7(),
                    RestaurantId = app.RestaurantId,
                    BranchId = second,
                    Number = 3,
                    QueueSequence = 1,
                    CreatedAt = midnight.AddHours(2)
                },
                new Order
                {
                    Id = Guid.CreateVersion7(),
                    RestaurantId = app.OtherRestaurantId,
                    BranchId = app.OtherBranchId,
                    Number = 4,
                    QueueSequence = 1,
                    CreatedAt = midnight.AddHours(1)
                });
            await db.SaveChangesAsync(ct);
        }

        const string filter = "?period=Custom&fromDate=2026-01-10&toDate=2026-01-11";
        var response = await owner.GetAsync($"/api/v1/owner/reports{filter}", ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var report = (await response.Content.ReadFromJsonAsync<ResponseModel<ReportResponse>>(ct))!.Data!;
        report.Summary.Created.ShouldBe(2);
        report.Summary.CancellationRate.ShouldBe(0.5);
        report.Previous.Created.ShouldBe(1);
        report.PreviousFromDate.ShouldBe(new DateOnly(2026, 1, 8));
        report.Daily.Select(day => day.Created).ShouldBe([2L, 0L]);
        report.Hourly.Count.ShouldBe(24);
        report.Hourly[0].Created.ShouldBe(1);
        report.Hourly[1].Created.ShouldBe(0);
        report.Hourly[2].Created.ShouldBe(1);
        report.Branches.Single(branch => branch.BranchId == app.BranchId).Previous.Created.ShouldBe(1);
        var scoped = await owner.GetFromJsonAsync<ResponseModel<ReportResponse>>($"/api/v1/owner/reports{filter}&branchId={app.BranchId}", ct);
        scoped!.Data!.Summary.Created.ShouldBe(1);
        scoped.Data.Hourly[2].Created.ShouldBe(0);
        (await owner.GetAsync($"/api/v1/owner/reports{filter}&branchId={app.OtherBranchId}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.GetAsync($"/api/v1/owner/reports.csv{filter}&branchId={app.OtherBranchId}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.GetAsync("/api/v1/owner/reports?period=Custom", ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var csv = await owner.GetStringAsync($"/api/v1/owner/reports.csv{filter}&branchId={app.BranchId}", ct);
        csv.ShouldContain("\"Day\",\"Current\",\"2026-01-11\",\"2026-01-11\",\"Asia/Amman\"");
        csv.ShouldContain("\"Total\",\"Previous\",\"2026-01-08\",\"2026-01-09\"");
        csv.ShouldNotContain("\"Second\"");
    }
}
