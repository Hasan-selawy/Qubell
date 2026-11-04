using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.IntegrationTests.Api;
using Qubell.TestSupport;

namespace Qubell.IntegrationTests.Realtime;

public sealed class RealtimeTestContext(
    RealtimeApiFactory factory,
    FakeWebPushSender push,
    string connectionString,
    Guid restaurantId,
    Guid otherRestaurantId,
    Guid branchId,
    Guid otherBranchId,
    Guid ownerId,
    Guid adminId,
    Guid branchUserId) : IAsyncDisposable
{
    public RealtimeApiFactory Factory { get; } = factory;
    public FakeWebPushSender Push { get; } = push;
    public string ConnectionString { get; } = connectionString;
    public Guid RestaurantId { get; } = restaurantId;
    public Guid OtherRestaurantId { get; } = otherRestaurantId;
    public Guid BranchId { get; } = branchId;
    public Guid OtherBranchId { get; } = otherBranchId;
    public Guid OwnerId { get; } = ownerId;
    public Guid AdminId { get; } = adminId;
    public Guid BranchUserId { get; } = branchUserId;

    public static async Task<RealtimeTestContext> CreateAsync(Database.PostgresAssemblyFixture postgres, CancellationToken ct)
    {
        var connection = await postgres.Postgres.CreateDatabaseAsync();
        await using (var connectionToReset = new Npgsql.NpgsqlConnection(connection))
        {
            await connectionToReset.OpenAsync(ct);
            var reset = await Respawn.Respawner.CreateAsync(connectionToReset, new Respawn.RespawnerOptions { DbAdapter = Respawn.DbAdapter.Postgres, SchemasToInclude = ["public"], TablesToIgnore = [new("__EFMigrationsHistory")] });
            await reset.ResetAsync(connectionToReset);
        }

        var a = new Restaurant { Id = Guid.CreateVersion7(), Name = "A", Slug = "aaa", TimeZone = "Asia/Amman" };
        var b = new Restaurant { Id = Guid.CreateVersion7(), Name = "B", Slug = "bbb" };
        var branch = new Branch { Id = Guid.CreateVersion7(), RestaurantId = a.Id, Name = "Counter A" };
        var other = new Branch { Id = Guid.CreateVersion7(), RestaurantId = b.Id, Name = "Counter B" };
        var owner = User(AccountKind.Owner, "owner");
        var admin = User(AccountKind.Admin, "admin");
        var cashier = User(AccountKind.Branch, "aaa.counter");
        await using var db = PostgresFixture.CreateDbContext(connection);
        db.AddRange(a, b, branch, other, owner, admin, cashier, new RestaurantOwner { RestaurantId = a.Id, UserId = owner.Id }, new BranchAccount { RestaurantId = a.Id, BranchId = branch.Id, UserId = cashier.Id, LoginName = "counter" }, new BranchCounter { BranchId = branch.Id }, new BranchCounter { BranchId = other.Id });
        await db.SaveChangesAsync(ct);

        var push = new FakeWebPushSender();
        return new(new RealtimeApiFactory(connection, push), push, connection, a.Id, b.Id, branch.Id, other.Id, owner.Id, admin.Id, cashier.Id);
    }

    private static AppUser User(AccountKind kind, string name)
    {
        var user = new AppUser { Id = Guid.CreateVersion7(), UserName = name, NormalizedUserName = name.ToUpperInvariant(), Kind = kind, TwoFactorEnabled = kind == AccountKind.Admin, SecurityStamp = Guid.NewGuid().ToString() };
        user.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().HashPassword(user, "GoodPassword123!");
        return user;
    }

    public async Task<HttpClient> ClientAsync(string kind, string host = "aaa", CancellationToken ct = default)
    {
        var client = Factory.CreateClient(new() { BaseAddress = new Uri($"https://{host}.qubell.test"), AllowAutoRedirect = false });
        var userId = kind switch { "Admin" => AdminId, "Owner" => OwnerId, _ => BranchUserId };
        var now = TimeProvider.System.GetUtcNow();
        var session = new UserSession { Id = Guid.CreateVersion7(), UserId = userId, ExpiresAt = now.AddHours(1), LastSeenAt = now };
        await using (var db = PostgresFixture.CreateDbContext(ConnectionString)) { db.Add(session); await db.SaveChangesAsync(ct); }
        var options = Factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get("Cookies");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity([new Claim("session_id", session.Id.ToString())], "Cookies")), new AuthenticationProperties { ExpiresUtc = session.ExpiresAt }, "Cookies");
        client.DefaultRequestHeaders.Add("Cookie", "__Host-qubell=" + options.TicketDataFormat.Protect(ticket));
        await AccountApiTests.PrepareAsync(client, ct);
        return client;
    }

    public static string? CookieHeader(HttpClient client) =>
        client.DefaultRequestHeaders.TryGetValues("Cookie", out var values) ? string.Join("; ", values) : null;

    public async ValueTask DisposeAsync() => await Factory.DisposeAsync();
}
