using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Shared.Common;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class OrderApiTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Set_next_number_updates_active_queue_and_preserves_branch_isolation()
    {
        const string path = "/api/v1/counter/runs/next-number";
        const string activePath = "/api/v1/counter/orders/active";
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct);
        using var wrongHost = await app.ClientAsync("Branch", "bbb", ct);
        using var replay = await wrongHost.PostAsJsonAsync(path, new { expectedRun = 1, nextNumber = 78 }, ct);
        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var invalid = await counter.PostAsJsonAsync(path, new { expectedRun = 1, nextNumber = 1_000_000_000 }, ct);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var response = await counter.PostAsJsonAsync(path, new { expectedRun = 1, nextNumber = 77 }, ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var numbering = (await response.Content.ReadFromJsonAsync<ResponseModel<RunResponse>>(ct))!.Data!;
        numbering.Run.ShouldBe(1);
        numbering.LastNumber.ShouldBe(76);
        numbering.QueueRevision.ShouldBe(1);
        (await counter.GetFromJsonAsync<ResponseModel<ActiveOrdersResponse>>(activePath, ct))!.Data!.Numbering.ShouldBe(numbering);
        (await CreatedAsync(counter, Guid.NewGuid(), null, ct)).Order.Number.ShouldBe(77);

        await using var db = PostgresFixture.CreateDbContext(app.ConnectionString);
        (await db.BranchCounters.SingleAsync(c => c.BranchId == app.OtherBranchId, ct)).LastNumber.ShouldBe(0);
        var audit = await db.AdminAuditLogs.SingleAsync(l => l.Action == "branch.set_next_number", ct);
        audit.ActorUserId.ShouldBe(app.BranchUserId);
        audit.EntityId.ShouldBe(app.BranchId);
    }

    internal static async Task<HttpResponseMessage> CreateAsync(HttpClient client, Guid key, int? number, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/counter/orders") { Content = JsonContent.Create(new CreateOrderRequest(number)) };
        request.Headers.Add("Idempotency-Key", key.ToString()); return await client.SendAsync(request, ct);
    }
    internal static async Task<CreatedOrderResponse> CreatedAsync(HttpClient client, Guid key, int? number, CancellationToken ct)
    {
        using var response = await CreateAsync(client, key, number, ct); response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ResponseModel<CreatedOrderResponse>>(ct))!.Data!;
    }
    [Fact]
    public async Task Lifecycle_revision_reset_qr_and_cross_tenant()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct); using var owner = await app.ClientAsync("Owner", ct: ct);
        var key = Guid.NewGuid(); var created = await CreatedAsync(counter, key, null, ct); var id = created.Order.Id;
        (await CreatedAsync(counter, key, null, ct)).Order.Id.ShouldBe(id);
        (await counter.GetAsync("/api/v1/counter/orders/active", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.GetAsync($"/api/v1/counter/orders/{id}/qr", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        foreach (var (action, revision) in new[] { ("ready", 0L), ("undo-ready", 1L), ("ready", 2L), ("collect", 3L), ("undo-collect", 4L) })
        { (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{id}/{action}", new OrderChangeRequest(revision), ct)).StatusCode.ShouldBe(HttpStatusCode.OK); }
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{id}/cancel", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await counter.PostAsJsonAsync("/api/v1/counter/runs/reset", new ResetRunRequest(1), ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{id}/cancel", new OrderChangeRequest(5), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.GetAsync("/api/v1/counter/orders/history", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.PostAsJsonAsync("/api/v1/counter/runs/reset", new ResetRunRequest(1), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.GetFromJsonAsync<ResponseModel<ActiveOrdersResponse>>("/api/v1/counter/orders/active", ct))!.Data!.Numbering.Run.ShouldBe(2);
        (await owner.GetAsync("/api/v1/owner/orders", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.GetAsync($"/api/v1/owner/orders?branchId={app.OtherBranchId}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var now = TimeProvider.System.GetUtcNow(); var other = new Order { Id = Guid.CreateVersion7(), RestaurantId = app.OtherRestaurantId, BranchId = app.OtherBranchId, Number = 1, QueueSequence = 999, CreatedAt = now };
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString)) { db.Add(other); await db.SaveChangesAsync(ct); }
        foreach (var action in new[] { "ready", "undo-ready", "collect", "undo-collect", "cancel" }) { (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{other.Id}/{action}", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound); }
        (await counter.GetAsync($"/api/v1/counter/orders/{other.Id}/qr", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await using var check = PostgresFixture.CreateDbContext(app.ConnectionString);
        (await check.NotificationOutbox.CountAsync(ct)).ShouldBe(2); (await check.OrderEvents.CountAsync(ct)).ShouldBe(7);
    }
    [Fact]
    public async Task Concurrent_updates_return_one_success_and_one_stale_conflict()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct); var created = await CreatedAsync(counter, Guid.NewGuid(), null, ct);
        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/ready", new OrderChangeRequest(0), ct)));
        responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1); responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        foreach (var response in responses) { response.Dispose(); }
    }
    [Fact]
    public async Task Parallel_auto_creation_and_manual_reservations()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct); using var admin = await app.ClientAsync("Admin", "admin", ct);
        var created = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => CreatedAsync(counter, Guid.NewGuid(), null, ct)));
        created.Select(c => c.Order.Number).Distinct().Count().ShouldBe(12);
        var key = Guid.NewGuid(); var retries = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => CreatedAsync(counter, key, null, ct)));
        retries.Select(c => c.Order.Id).Distinct().Count().ShouldBe(1);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{app.RestaurantId}/numbering-mode", new { mode = "MANUAL" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CreateAsync(counter, Guid.NewGuid(), 1, ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var manual = await CreatedAsync(counter, Guid.NewGuid(), 14, ct); manual.Order.Number.ShouldBe(14);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{manual.Order.Id}/cancel", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await CreateAsync(counter, Guid.NewGuid(), 14, ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{app.RestaurantId}/numbering-mode", new { mode = "AUTO" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var next = await CreatedAsync(counter, Guid.NewGuid(), null, ct); next.Order.Number.ShouldBe(15);
    }
}
