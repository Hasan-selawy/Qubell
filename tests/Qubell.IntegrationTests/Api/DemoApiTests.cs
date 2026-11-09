using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Infrastructure.Models;
using Qubell.Shared.Common;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class DemoApiTests(Database.PostgresAssemblyFixture postgres)
{
    private static async Task<HttpClient> Visitor(ApiFactory factory, CancellationToken ct)
    {
        var client = factory.CreateClient(new() { BaseAddress = new Uri("https://qubell.test"), AllowAutoRedirect = false }); await AccountApiTests.PrepareAsync(client, ct); return client;
    }
    private static async Task<CreatedOrderResponse> Create(HttpClient client, int number, CancellationToken ct)
    {
        var response = await client.PostAsJsonAsync("/api/v1/demo/orders", new { number, key = Guid.NewGuid() }, ct); response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ResponseModel<CreatedOrderResponse>>(ct))!.Data!;
    }
    [Fact]
    public async Task Demo_queue_is_session_scoped_and_changes_without_order_revision()
    {
        var ct = TestContext.Current.CancellationToken; await using var context = await ApiTestContext.CreateAsync(postgres, ct);
        using var a = await Visitor(context.Factory, ct); using var b = await Visitor(context.Factory, ct);
        (await a.PostAsync("/api/v1/demo/start", null, ct)).EnsureSuccessStatusCode();
        (await b.PostAsync("/api/v1/demo/start", null, ct)).EnsureSuccessStatusCode();
        await Create(b, 1, ct);
        var first = await Create(a, 99, ct); var target = await Create(a, 2, ct);
        var path = "/api/v1/demo/guest/orders/" + target.GuestUrl!.Split('/')[^1];
        var before = (await a.GetFromJsonAsync<ResponseModel<Qubell.Application.ApiModels.GuestDtos.GuestResponse>>(path, ct))!.Data!;
        before.OrdersAhead.ShouldBe(1);
        (await a.PostAsJsonAsync($"/api/v1/demo/orders/{first.Order.Id}/ready", new { expectedRevision = first.Order.Revision }, ct)).EnsureSuccessStatusCode();
        var after = (await a.GetFromJsonAsync<ResponseModel<Qubell.Application.ApiModels.GuestDtos.GuestResponse>>(path, ct))!.Data!;
        after.OrdersAhead.ShouldBe(0); after.Revision.ShouldBe(before.Revision);
    }
    [Fact]
    public async Task Anonymous_lifecycle_isolation_and_end_revocation()
    {
        var ct = TestContext.Current.CancellationToken; await using var context = await ApiTestContext.CreateAsync(postgres, ct);
        await using var otherFactory = new ApiFactory(context.ConnectionString); await using var guestFactory = new ApiFactory(context.ConnectionString);
        using var a = await Visitor(context.Factory, ct); using var b = await Visitor(otherFactory, ct);
        var start = await a.PostAsJsonAsync("/api/v1/demo/start", new { }, ct); start.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cookie = start.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-qubell-demo=", StringComparison.Ordinal)); cookie.ShouldContain("httponly"); cookie.ShouldContain("secure"); cookie.ShouldContain("samesite=strict"); cookie.ShouldNotContain("domain=");
        (await b.PostAsJsonAsync("/api/v1/demo/start", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = await Create(a, 142, ct); created.GuestUrl.ShouldStartWith("https://qubell.test/demo/o/"); var token = created.GuestUrl!.Split('/').Last(); var id = created.Order.Id;
        (await b.GetFromJsonAsync<ResponseModel<List<CreatedOrderResponse>>>("/api/v1/demo/orders", ct))!.Data.ShouldBeEmpty();
        (await b.PostAsJsonAsync($"/api/v1/demo/orders/{id}/ready", new { expectedRevision = 1 }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await b.GetAsync($"/api/v1/demo/orders/{id}/qr", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var qr = (await a.GetFromJsonAsync<ResponseModel<QrResponse>>($"/api/v1/demo/orders/{id}/qr", ct))!.Data!;
        qr.GuestUrl.ShouldBe(created.GuestUrl); qr.Image.Length.ShouldBeGreaterThan(100);
        using var guest = await Visitor(guestFactory, ct);
        (await guest.GetAsync($"/api/v1/demo/guest/orders/{token}", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var denied = await guest.PostAsJsonAsync($"/api/v1/demo/orders/{id}/ready", new { expectedRevision = 1 }, ct); denied.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, await denied.Content.ReadAsStringAsync(ct));
        (await a.PostAsJsonAsync($"/api/v1/demo/orders/{id}/collect", new { expectedRevision = 1 }, ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        foreach (var step in new[] { ("ready", 1), ("undo-ready", 2), ("ready", 3), ("collect", 4), ("undo-collect", 5), ("cancel", 6) })
            (await a.PostAsJsonAsync($"/api/v1/demo/orders/{id}/{step.Item1}", new { expectedRevision = step.Item2 }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await a.PostAsJsonAsync($"/api/v1/demo/orders/{id}/ready", new { expectedRevision = 1 }, ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var tenant = await context.ClientAsync("Branch", ct: ct);
        (await tenant.PostAsJsonAsync("/api/v1/demo/start", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await a.PostAsJsonAsync("/api/v1/counter/orders", new { number = 100 }, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await using (var db = PostgresFixture.CreateDbContext(context.ConnectionString))
        {
            (await db.Orders.IgnoreQueryFilters().CountAsync(ct)).ShouldBe(0); (await db.NotificationOutbox.IgnoreQueryFilters().CountAsync(ct)).ShouldBe(0); (await db.Restaurants.IgnoreQueryFilters().CountAsync(ct)).ShouldBe(2);
        }
        (await a.PostAsJsonAsync("/api/v1/demo/end", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await guest.GetAsync($"/api/v1/demo/guest/orders/{token}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await a.GetAsync("/api/v1/demo/orders", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
    [Fact]
    public async Task Limits_expiry_csrf_and_idempotency()
    {
        var ct = TestContext.Current.CancellationToken; var connection = await postgres.Postgres.CreateDatabaseAsync(); await using var factory = new ApiFactory(connection);
        using var a = await Visitor(factory, ct);
        (await a.PostAsJsonAsync("/api/v1/demo/start", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var key = Guid.NewGuid(); var payload = new { number = 1, key };
        var first = await a.PostAsJsonAsync("/api/v1/demo/orders", payload, ct); first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = (await first.Content.ReadFromJsonAsync<ResponseModel<CreatedOrderResponse>>(ct))!.Data!;
        (await a.PostAsJsonAsync("/api/v1/demo/orders", payload, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await a.PostAsJsonAsync("/api/v1/demo/orders", new { number = 1, key = Guid.NewGuid() }, ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await a.PostAsJsonAsync("/api/v1/demo/orders", new { number = 0, key = Guid.NewGuid() }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        for (var number = 2; number <= 20; number++) await Create(a, number, ct);
        var limit = await a.PostAsJsonAsync("/api/v1/demo/orders", new { number = 21, key = Guid.NewGuid() }, ct); limit.StatusCode.ShouldBe(HttpStatusCode.Conflict); (await limit.Content.ReadAsStringAsync(ct)).ShouldContain("ORDER_LIMIT");
        a.DefaultRequestHeaders.Remove("X-XSRF-TOKEN"); (await a.PostAsJsonAsync("/api/v1/demo/end", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden); await AccountApiTests.PrepareAsync(a, ct);
        await using (var db = PostgresFixture.CreateDbContext(connection)) { var session = await db.Set<DemoSession>().SingleAsync(ct); session.ExpiresAt = TimeProvider.System.GetUtcNow().AddSeconds(-1); await db.SaveChangesAsync(ct); }
        var expired = await a.GetAsync("/api/v1/demo/orders", ct); expired.StatusCode.ShouldBe(HttpStatusCode.Unauthorized); expired.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith("__Host-qubell-demo=;", StringComparison.Ordinal));
        (await a.GetAsync("/api/v1/demo/guest/orders/" + created.GuestUrl!.Split('/').Last(), ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        for (var i = 0; i < 4; i++) { (await a.PostAsJsonAsync("/api/v1/demo/start", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK); await a.PostAsJsonAsync("/api/v1/demo/end", new { }, ct); }
        (await a.PostAsJsonAsync("/api/v1/demo/start", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }
}
