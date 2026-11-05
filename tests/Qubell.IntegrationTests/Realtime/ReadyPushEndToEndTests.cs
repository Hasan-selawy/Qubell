using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Models.Enums;
using Qubell.IntegrationTests.Api;
using Qubell.Shared.Common;
using Qubell.TestSupport;
using Shouldly;
using Xunit;

namespace Qubell.IntegrationTests.Realtime;

public sealed class ReadyPushEndToEndTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Ready_writes_outbox_worker_dispatch_sends_push()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await RealtimeTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct);
        var created = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        var token = created.GuestUrl!.Split('/')[^1];
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        await AccountApiTests.PrepareAsync(guest, ct);
        (await guest.PostAsJsonAsync($"/api/v1/guest/orders/{token}/push-subscriptions", GuestApiTests.Push(1), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/ready", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            var item = await db.NotificationOutbox.SingleAsync(ct);
            item.Status.ShouldBe(OutboxStatus.Pending);
            item.OrderId.ShouldBe(created.Order.Id);
            item.OrderRevision.ShouldBe(1);
        }

        guest.Dispose(); // No guest HTTP client/tab remains when the worker dispatches.
        await using (var scope = app.Factory.Services.CreateAsyncScope())
        {
            var processed = await scope.ServiceProvider.GetRequiredService<IOutboxDispatchService>().ProcessDueAsync(10, ct);
            processed.ShouldBe(1);
        }

        app.Push.Calls.Count.ShouldBe(1);
        using (var doc = JsonDocument.Parse(app.Push.Calls[0].PayloadJson))
        {
            doc.RootElement.GetProperty("kind").GetString().ShouldBe("ORDER_READY");
            doc.RootElement.GetProperty("title").GetString().ShouldBe("A");
            doc.RootElement.GetProperty("body").GetString()!.ShouldContain("1");
            doc.RootElement.GetProperty("tag").GetString().ShouldBe(created.Order.Id.ToString("N"));
        }

        await using var check = PostgresFixture.CreateDbContext(app.ConnectionString);
        var outbox = await check.NotificationOutbox.SingleAsync(ct);
        outbox.Status.ShouldBe(OutboxStatus.Sent);
        outbox.ProcessedAt.ShouldNotBeNull();
        (await check.PushDeliveries.CountAsync(d => d.OutboxId == outbox.Id && d.Status == DeliveryStatus.Accepted, ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Ready_push_expires_when_order_no_longer_ready()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await RealtimeTestContext.CreateAsync(postgres, ct);
        using var counter = await app.ClientAsync("Branch", ct: ct);
        var created = await OrderApiTests.CreatedAsync(counter, Guid.NewGuid(), null, ct);
        var token = created.GuestUrl!.Split('/')[^1];
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        await AccountApiTests.PrepareAsync(guest, ct);
        (await guest.PostAsJsonAsync($"/api/v1/guest/orders/{token}/push-subscriptions", GuestApiTests.Push(1), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/ready", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/undo-ready", new OrderChangeRequest(1), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await using (var scope = app.Factory.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<IOutboxDispatchService>().ProcessDueAsync(10, ct)).ShouldBe(0);
        }

        app.Push.Calls.Count.ShouldBe(0);
        await using var check = PostgresFixture.CreateDbContext(app.ConnectionString);
        (await check.NotificationOutbox.SingleAsync(ct)).Status.ShouldBe(OutboxStatus.Expired);
    }
}
