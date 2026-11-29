using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Shared.Common;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class BranchLookupApiTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Latest_claims_distinct_fresh_preparing_orders_in_the_current_branch_run()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct);
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        using var other = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") });
        await AccountApiTests.PrepareAsync(guest, ct);
        await AccountApiTests.PrepareAsync(other, ct);
        var path = $"/api/v1/guest/branches/{app.BranchId}/latest";
        using var empty = await guest.PostAsync(path, null, ct);
        empty.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var created = new List<CreatedOrderResponse>();
        for (var i = 0; i < 7; i++)
        {
            created.Add(await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct));
        }
        var now = TimeProvider.System.GetUtcNow();
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            var rows = await db.Orders.OrderBy(o => o.QueueSequence).ToListAsync(ct);
            rows[2].CreatedAt = now.AddMinutes(-4);
            rows[3].Status = OrderStatus.Ready;
            rows[3].ReadyAt = now;
            rows[4].Status = OrderStatus.Cancelled;
            rows[4].CancelledAt = now;
            rows[5].Run = 2;
            await db.SaveChangesAsync(ct);
        }

        using var wrongHost = await other.PostAsync(path, null, ct);
        wrongHost.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var manual = await guest.PostAsJsonAsync("/api/v1/guest/branches/lookup", new BranchLookupRequest(app.BranchId, "7"), ct);
        manual.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var newest = await guest.PostAsync(path, null, ct);
        (await ReadClaimOrderAsync(guest, newest, ct)).ShouldBe(created[1].Order.Id);

        // Two simultaneous scans competing for the one remaining eligible order.
        var attempts = await Task.WhenAll(guest.PostAsync(path, null, ct), guest.PostAsync(path, null, ct));
        using var winner = attempts.Single(r => r.StatusCode == HttpStatusCode.OK);
        using var loser = attempts.Single(r => r.StatusCode == HttpStatusCode.NotFound);
        (await ReadClaimOrderAsync(guest, winner, ct)).ShouldBe(created[0].Order.Id);

        await using var check = PostgresFixture.CreateDbContext(app.ConnectionString);
        var claimed = await check.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM orders WHERE branch_claimed_at IS NOT NULL""").ToListAsync(ct);
        claimed.ShouldBe(new[] { created[0].Order.Id, created[1].Order.Id, created[6].Order.Id }, ignoreOrder: true);
        (await check.GuestLinks.CountAsync(ct)).ShouldBe(10);
    }

    private static async Task<Guid> ReadClaimOrderAsync(HttpClient guest, HttpResponseMessage response, CancellationToken ct)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var claim = (await response.Content.ReadFromJsonAsync<ResponseModel<BranchLookupResponse>>(ct))!.Data!;
        var url = new Uri(claim.GuestUrl);
        url.Host.ShouldBe("aaa.qubell.test");
        var token = url.Segments[^1];
        return (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>($"/api/v1/guest/orders/{token}", ct))!.Data!.OrderId;
    }

    [Fact]
    public async Task Branch_lookup_issues_fresh_bearers_and_scopes_active_current_run_orders()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct);
        var created = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        using var other = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") });
        await AccountApiTests.PrepareAsync(guest, ct); await AccountApiTests.PrepareAsync(other, ct);
        var path = $"/api/v1/guest/branches/{app.BranchId}";
        (await guest.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await other.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var request = new BranchLookupRequest(app.BranchId, " \u0660\u0660\u0661 ");
        (await other.PostAsJsonAsync("/api/v1/guest/branches/lookup", request, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var first = await guest.PostAsJsonAsync("/api/v1/guest/branches/lookup", request, ct);
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var url = (await first.Content.ReadFromJsonAsync<ResponseModel<BranchLookupResponse>>(ct))!.Data!.GuestUrl;
        var second = await guest.PostAsJsonAsync("/api/v1/guest/branches/lookup", request with { Number = "1" }, ct);
        (await second.Content.ReadFromJsonAsync<ResponseModel<BranchLookupResponse>>(ct))!.Data!.GuestUrl.ShouldNotBe(url);
        var token = url.Split('/')[^1];
        var order = (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>($"/api/v1/guest/orders/{token}", ct))!.Data!;
        order.OrderId.ShouldBe(created.Order.Id);
        (await guest.PostAsJsonAsync("/api/v1/guest/branches/lookup", request with { Number = "bad" }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        foreach (var status in new[] { OrderStatus.Ready, OrderStatus.Collected, OrderStatus.Cancelled })
        {
            await using var db = PostgresFixture.CreateDbContext(app.ConnectionString);
            var entity = await db.Orders.SingleAsync(ct); entity.Status = status;
            if (status == OrderStatus.Ready) { entity.ReadyAt = TimeProvider.System.GetUtcNow(); }
            if (status == OrderStatus.Collected) { entity.CollectedAt = TimeProvider.System.GetUtcNow(); }
            if (status == OrderStatus.Cancelled) { entity.ReadyAt = null; entity.CollectedAt = null; entity.CancelledAt = TimeProvider.System.GetUtcNow(); }
            await db.SaveChangesAsync(ct);
            (await guest.PostAsJsonAsync("/api/v1/guest/branches/lookup", request, ct)).StatusCode.ShouldBe(status == OrderStatus.Ready ? HttpStatusCode.OK : HttpStatusCode.NotFound);
        }
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            var entity = await db.Orders.SingleAsync(ct); entity.Status = OrderStatus.Preparing; entity.ReadyAt = null; entity.CollectedAt = null; entity.CancelledAt = null;
            (await db.BranchCounters.SingleAsync(b => b.BranchId == app.BranchId, ct)).Run++;
            await db.SaveChangesAsync(ct);
        }
        (await guest.PostAsJsonAsync("/api/v1/guest/branches/lookup", request, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
    [Fact]
    public async Task Branch_QR_is_stable_authorized_and_contains_only_branch_URL()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var owner = await app.ClientAsync("Owner", ct: ct);
        using var admin = await app.ClientAsync("Admin", "admin", ct);
        var path = $"/api/v1/owner/branches/{app.BranchId}/qr";
        var qr = (await owner.GetFromJsonAsync<ResponseModel<QrResponse>>(path, ct))!.Data!;
        qr.GuestUrl.ShouldBe($"https://aaa.qubell.test/b/{app.BranchId}"); qr.Image.Length.ShouldBeGreaterThan(100);
        var again = (await owner.GetFromJsonAsync<ResponseModel<QrResponse>>(path, ct))!.Data!;
        again.GuestUrl.ShouldBe(qr.GuestUrl); again.Image.ShouldBe(qr.Image);
        (await owner.GetAsync($"/api/v1/owner/branches/{app.OtherBranchId}/qr", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var listed = (await admin.GetFromJsonAsync<ResponseModel<Qubell.Application.ApiModels.BranchDtos.BranchResponse[]>>($"/api/v1/admin/branches/{app.RestaurantId}", ct))!.Data!;
        listed.Length.ShouldBe(1); listed[0].Id.ShouldBe(app.BranchId);
        (await owner.GetAsync($"/api/v1/admin/branches/{app.RestaurantId}", ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var adminQr = (await admin.GetFromJsonAsync<ResponseModel<QrResponse>>($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/qr", ct))!.Data!;
        adminQr.GuestUrl.ShouldBe(qr.GuestUrl);
        await using var db = PostgresFixture.CreateDbContext(app.ConnectionString);
        (await db.GuestLinks.CountAsync(ct)).ShouldBe(0);
    }
}
