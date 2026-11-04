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
}
