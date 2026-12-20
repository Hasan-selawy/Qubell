using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Shared.Common;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class GuestApiTests(Database.PostgresAssemblyFixture postgres)
{
    internal static PushRequest Push(int device) => new($"https://fcm.googleapis.com/send/device{device}", Convert.ToBase64String(new byte[] { 4 }.Concat(new byte[64]).ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_'), Convert.ToBase64String(new byte[16]).TrimEnd('=').Replace('+', '-').Replace('/', '_'));
    [Fact]
    public async Task Queue_counts_preparing_orders_by_sequence_and_excludes_other_branches_and_restaurants()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct);
        var earlier = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        var target = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            var branch = new Qubell.Infrastructure.Models.Branch { Id = Guid.CreateVersion7(), RestaurantId = app.RestaurantId, Name = "Other A" };
            db.Add(branch);
            db.AddRange(new Qubell.Infrastructure.Models.Order { Id = Guid.CreateVersion7(), RestaurantId = app.RestaurantId, BranchId = branch.Id, Number = 77, QueueSequence = 0 },
                new Qubell.Infrastructure.Models.Order { Id = Guid.CreateVersion7(), RestaurantId = app.OtherRestaurantId, BranchId = app.OtherBranchId, Number = 77, QueueSequence = 0 });
            await db.SaveChangesAsync(ct);
        }
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        using var other = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") });
        var path = "/api/v1/guest/orders/" + target.GuestUrl!.Split('/')[^1];
        (await other.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>(path, ct))!.Data!.OrdersAhead.ShouldBe(1);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{earlier.Order.Id}/ready", new OrderChangeRequest(0), ct)).EnsureSuccessStatusCode();
        var next = (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>(path, ct))!.Data!;
        next.OrdersAhead.ShouldBe(0); next.Revision.ShouldBe(target.Order.Revision);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{target.Order.Id}/ready", new OrderChangeRequest(0), ct)).EnsureSuccessStatusCode();
        (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>(path, ct))!.Data!.OrdersAhead.ShouldBeNull();
    }
    [Fact]
    public async Task Guest_links_push_cap_upsert_unsubscribe_and_collection()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct); var created = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct); var token = created.GuestUrl!.Split('/')[^1]; var path = $"/api/v1/guest/orders/{token}";
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") }); await AccountApiTests.PrepareAsync(guest, ct);
        using var other = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") }); await AccountApiTests.PrepareAsync(other, ct);
        (await guest.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await other.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await other.PostAsJsonAsync(path + "/push-subscriptions", Push(0), ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var response = await guest.PostAsJsonAsync(path + "/push-subscriptions", Push(0), ct); response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await response.Content.ReadFromJsonAsync<ResponseModel<Guid>>(ct))!.Data;
        var upsert = await guest.PostAsJsonAsync(path + "/push-subscriptions", Push(0), ct); (await upsert.Content.ReadFromJsonAsync<ResponseModel<Guid>>(ct))!.Data.ShouldBe(id);
        for (var i = 1; i < 5; i++) { (await guest.PostAsJsonAsync(path + "/push-subscriptions", Push(i), ct)).StatusCode.ShouldBe(HttpStatusCode.OK); }
        (await guest.PostAsJsonAsync(path + "/push-subscriptions", Push(5), ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await other.DeleteAsync(path + $"/push-subscriptions/{id}", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await guest.DeleteAsync(path + $"/push-subscriptions/{id}", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await guest.PostAsJsonAsync(path + "/collect", new { }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString)) { var branch = await db.Branches.SingleAsync(b => b.Id == app.BranchId, ct); branch.ReviewUrl = "https://example.com/review"; branch.SocialUrl = "https://example.org/social"; await db.SaveChangesAsync(ct); }
        var before = (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>(path, ct))!.Data!; before.ReviewUrl.ShouldBeNull(); before.SocialUrl.ShouldBeNull();
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/ready", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/collect", new OrderChangeRequest(1), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var after = (await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>(path, ct))!.Data!; after.ReviewUrl.ShouldBe("https://example.com/review"); after.SocialUrl.ShouldBe("https://example.org/social");
        (await guest.PostAsJsonAsync(path + "/push-subscriptions", Push(0), ct)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        await using var check = PostgresFixture.CreateDbContext(app.ConnectionString); (await check.PushSubscriptions.CountAsync(ct)).ShouldBe(0);
        var link = await check.GuestLinks.SingleAsync(ct); link.TokenHash.Length.ShouldBe(32); link.ExpiresAt.ShouldBeGreaterThan(link.CreatedAt.AddHours(23));
    }
    [Fact]
    public async Task Cancelled_and_expired_tokens_are_not_found()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct); using var counter = await app.ClientAsync("Branch", ct: ct);
        var created = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct); var path = "/api/v1/guest/orders/" + created.GuestUrl!.Split('/')[^1];
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/cancel", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") }); (await guest.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var second = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString)) { var link = await db.GuestLinks.SingleAsync(l => l.OrderId == second.Order.Id, ct); link.ExpiresAt = TimeProvider.System.GetUtcNow().AddHours(-1); link.CreatedAt = link.ExpiresAt.AddHours(-24); await db.SaveChangesAsync(ct); }
        (await guest.GetAsync("/api/v1/guest/orders/" + second.GuestUrl!.Split('/')[^1], ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
