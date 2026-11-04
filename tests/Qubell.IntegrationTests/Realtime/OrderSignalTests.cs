using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Integrations.WebPush.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.IntegrationTests.Api;
using Qubell.TestSupport;
using Shouldly;
using Xunit;

namespace Qubell.IntegrationTests.Realtime;

public sealed class OrderSignalTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Ready_publishes_changed_signal_for_own_branch_order()
    {
        var ct = TestContext.Current.CancellationToken;
        var recorder = new RecordingOrderSignals();
        var connection = await postgres.Postgres.CreateDatabaseAsync();
        await using (var connectionToReset = new Npgsql.NpgsqlConnection(connection))
        {
            await connectionToReset.OpenAsync(ct);
            var reset = await Respawn.Respawner.CreateAsync(connectionToReset, new Respawn.RespawnerOptions { DbAdapter = Respawn.DbAdapter.Postgres, SchemasToInclude = ["public"], TablesToIgnore = [new("__EFMigrationsHistory")] });
            await reset.ResetAsync(connectionToReset);
        }

        var restaurant = new Restaurant { Id = Guid.CreateVersion7(), Name = "A", Slug = "aaa", TimeZone = "Asia/Amman" };
        var otherRestaurant = new Restaurant { Id = Guid.CreateVersion7(), Name = "B", Slug = "bbb" };
        var branch = new Branch { Id = Guid.CreateVersion7(), RestaurantId = restaurant.Id, Name = "Counter A" };
        var otherBranch = new Branch { Id = Guid.CreateVersion7(), RestaurantId = otherRestaurant.Id, Name = "Counter B" };
        var cashier = new AppUser { Id = Guid.CreateVersion7(), UserName = "aaa.counter", NormalizedUserName = "AAA.COUNTER", Kind = AccountKind.Branch, SecurityStamp = Guid.NewGuid().ToString() };
        cashier.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().HashPassword(cashier, "GoodPassword123!");
        await using (var db = PostgresFixture.CreateDbContext(connection))
        {
            db.AddRange(restaurant, otherRestaurant, branch, otherBranch, cashier, new BranchAccount { RestaurantId = restaurant.Id, BranchId = branch.Id, UserId = cashier.Id, LoginName = "counter" }, new BranchCounter { BranchId = branch.Id }, new BranchCounter { BranchId = otherBranch.Id });
            await db.SaveChangesAsync(ct);
        }

        await using var factory = new SignalApiFactory(connection, recorder);
        var client = factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test"), AllowAutoRedirect = false });
        var now = TimeProvider.System.GetUtcNow();
        var session = new UserSession { Id = Guid.CreateVersion7(), UserId = cashier.Id, ExpiresAt = now.AddHours(1), LastSeenAt = now };
        await using (var db = PostgresFixture.CreateDbContext(connection)) { db.Add(session); await db.SaveChangesAsync(ct); }
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity([new Claim("session_id", session.Id.ToString())], "Cookies")), new AuthenticationProperties { ExpiresUtc = session.ExpiresAt }, "Cookies");
        client.DefaultRequestHeaders.Add("Cookie", "__Host-qubell=" + options.TicketDataFormat.Protect(ticket));
        await AccountApiTests.PrepareAsync(client, ct);

        var created = await OrderApiTests.CreatedAsync(client, Guid.NewGuid(), null, ct);
        (await client.PostAsJsonAsync($"/api/v1/counter/orders/{created.Order.Id}/ready", new OrderChangeRequest(0), ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        recorder.Changes.ShouldContain(c => c.OrderId == created.Order.Id && c.Revision == 1 && c.BranchId == branch.Id);
        recorder.Changes.ShouldNotContain(c => c.BranchId == otherBranch.Id);
    }
}

public sealed class RecordingOrderSignals : IOrderSignals
{
    public ConcurrentBag<(Guid RestaurantId, Guid BranchId, Guid OrderId, long Revision)> Changes { get; } = [];

    public Task ChangedAsync(Guid restaurantId, Guid branchId, Guid orderId, long revision, CancellationToken ct)
    {
        Changes.Add((restaurantId, branchId, orderId, revision));
        return Task.CompletedTask;
    }
}

file sealed class SignalApiFactory(string connectionString, RecordingOrderSignals signals) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Qubell"] = connectionString,
            ["App:RootDomain"] = "qubell.test",
            ["WebPush:PublicKey"] = "BNn-test-public-key-for-vapid-configuration-xx",
            ["WebPush:PrivateKey"] = "test-private-key-for-vapid-configuration",
            ["WebPush:Subject"] = "mailto:test@qubell.test",
        }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IWebPushSender>();
            services.AddSingleton<IWebPushSender>(new FakeWebPushSender());
            services.RemoveAll<IOrderSignals>();
            services.AddSingleton<IOrderSignals>(signals);
        });
    }
}
