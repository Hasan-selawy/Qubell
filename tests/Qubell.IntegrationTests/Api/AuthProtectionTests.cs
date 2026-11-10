using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Qubell.TestSupport;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class AuthProtectionTests(Database.PostgresAssemblyFixture postgres)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Admin_email_password_login_preserves_protections(bool previouslyEnrolled)
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var client = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        (await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "owner", password = "wrong" }, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        await AccountApiTests.PrepareAsync(client, ct);
        for (var i = 0; i < 5; i++) { (await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "missing", password = "wrong" }, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized); }
        (await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "missing", password = "wrong" }, ct)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        // Reset the intentionally global IP throttle before exercising admin sign-in.
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        {
            await db.LoginThrottles.ExecuteDeleteAsync(ct);
            var user = await db.Users.SingleAsync(u => u.Id == app.AdminId, ct); user.Email = "admin@example.test"; user.NormalizedEmail = "ADMIN@EXAMPLE.TEST";
            user.TwoFactorEnabled = previouslyEnrolled; await db.SaveChangesAsync(ct);
        }
        using var admin = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://admin.qubell.test") }); await AccountApiTests.PrepareAsync(admin, ct);
        var first = await admin.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "admin@example.test", password = "GoodPassword123!" }, ct); first.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await first.Content.ReadAsStringAsync(ct)).ShouldContain("\"requiresTwoFactor\":false");
        var cookie = first.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-qubell=", StringComparison.Ordinal));
        cookie.ShouldContain("secure"); cookie.ShouldContain("httponly"); cookie.ShouldContain("samesite=strict");
        (await admin.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var wrongHost = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test"), HandleCookies = false, AllowAutoRedirect = false });
        wrongHost.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        (await wrongHost.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await using (var db = PostgresFixture.CreateDbContext(app.ConnectionString))
        { var user = await db.Users.SingleAsync(u => u.Id == app.AdminId, ct); user.DisabledAt = TimeProvider.System.GetUtcNow(); await db.SaveChangesAsync(ct); }
        (await admin.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
    [Fact]
    public async Task Password_reset_and_archiving_revoke_counter_sessions()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct); using var owner = await app.ClientAsync("Owner", ct: ct); using var counter = await app.ClientAsync("Branch", ct: ct);
        (await counter.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PostAsJsonAsync($"/api/v1/owner/branches/{app.BranchId}/reset-password", new { password = "NewPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await counter.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var second = await app.ClientAsync("Branch", ct: ct); using var admin = await app.ClientAsync("Admin", "admin", ct);
        (await admin.PostAsync($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/archive", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await second.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await admin.PostAsync($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/restore", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await second.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
    [Fact]
    public async Task Branding_logo_bytes_are_normalized_and_scoped()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct); using var owner = await app.ClientAsync("Owner", ct: ct);
        // Generate valid PNG bytes through the same installed graphics primitive, without depending on fixture files.
        using var bitmap = new SkiaSharp.SKBitmap(2, 2); using var image = SkiaSharp.SKImage.FromBitmap(bitmap); using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        var response = await owner.PutAsJsonAsync("/api/v1/owner/logo", new { content = data.ToArray() }, ct); response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct)); var hash = json.RootElement.GetProperty("data").GetProperty("hash").GetString();
        var path = $"/api/v1/public/logos/{app.RestaurantId}/{hash}";
        using var publicClient = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") }); var logo = await publicClient.GetAsync(path, ct); logo.StatusCode.ShouldBe(HttpStatusCode.OK); logo.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        using var other = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") }); (await other.GetAsync(path, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await publicClient.GetAsync("/health", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
