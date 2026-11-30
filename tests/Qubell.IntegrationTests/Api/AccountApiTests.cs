using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class AccountApiTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Owner_login_me_logout_and_cross_tenant_isolation()
    {
        var ct = TestContext.Current.CancellationToken;
        var connection = await postgres.Postgres.CreateDatabaseAsync();
        await using (var db = PostgresFixture.CreateDbContext(connection))
        {
            var a = new Restaurant { Id = Guid.CreateVersion7(), Name = "A", Slug = "aaa" };
            var b = new Restaurant { Id = Guid.CreateVersion7(), Name = "B", Slug = "bbb" };
            var user = new AppUser { Id = Guid.CreateVersion7(), Kind = AccountKind.Owner, UserName = "owner", NormalizedUserName = "OWNER", SecurityStamp = "stamp" };
            user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, "GoodPassword123!");
            db.AddRange(a, b, user, new RestaurantOwner { RestaurantId = a.Id, UserId = user.Id }); await db.SaveChangesAsync(ct);
        }
        await using var factory = new ApiFactory(connection);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test"), AllowAutoRedirect = false });
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await PrepareAsync(client, ct);
        var signedIn = await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "owner", password = "GoodPassword123!" }, ct);
        signedIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        // Replay A's cookie on B to test server-side membership validation, beyond host-only cookie protection.
        using var other = factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test"), HandleCookies = false });
        other.DefaultRequestHeaders.Add("Cookie", signedIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-qubell=", StringComparison.Ordinal)).Split(';')[0]);
        (await other.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await PrepareAsync(client, ct);
        (await client.PostAsync("/api/v1/auth/logout", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
    internal static async Task PrepareAsync(HttpClient client, CancellationToken ct, string scope = "")
    {
        using var response = await client.GetAsync(scope + "/api/v1/auth/me", ct);
        response.Headers.Contains("Set-Cookie").ShouldBeTrue("the selected scope must issue a CSRF token");
        var value = response.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal)).Split(';')[0]["XSRF-TOKEN=".Length..];
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN"); client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(value));
        client.DefaultRequestHeaders.Remove("Origin"); client.DefaultRequestHeaders.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
    }
}

