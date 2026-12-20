using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class RestaurantApiTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Social_link_can_be_saved_independently_and_cleared()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var owner = await app.ClientAsync("Owner", ct: ct);
        var path = $"/api/v1/owner/branches/{app.BranchId}/review-url";
        const string social = "https://example.org/social";
        var saved = await owner.PutAsJsonAsync(path, new { socialUrl = social }, ct);
        saved.EnsureSuccessStatusCode();
        using var data = JsonDocument.Parse(await saved.Content.ReadAsStringAsync(ct));
        data.RootElement.GetProperty("data").GetProperty("socialUrl").GetString().ShouldBe(social);

        var legacy = await owner.PutAsJsonAsync(path, new { reviewUrl = "https://example.org/review" }, ct);
        legacy.EnsureSuccessStatusCode();
        (await legacy.Content.ReadAsStringAsync(ct)).ShouldContain(social);

        var cleared = await owner.PutAsJsonAsync(path, new { socialUrl = "" }, ct);
        cleared.EnsureSuccessStatusCode();
        (await cleared.Content.ReadAsStringAsync(ct)).ShouldNotContain(social);
    }

    [Fact]
    public async Task Management_journey_and_tenant_isolation()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var admin = await app.ClientAsync("Admin", "admin", ct); using var owner = await app.ClientAsync("Owner", ct: ct);
        (await admin.GetAsync("/api/v1/admin/owners", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = await admin.PostAsJsonAsync("/api/v1/admin/owners", new { login = "newowner", name = "New Owner", password = "Eight9!x" }, ct); created.StatusCode.ShouldBe(HttpStatusCode.OK);
        var uid = JsonDocument.Parse(await created.Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data").GetProperty("id").GetGuid();
        (await admin.PostAsJsonAsync($"/api/v1/admin/owners/{uid}/reset-password", new { password = "Test2!xy" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsync($"/api/v1/admin/owners/{uid}/disable", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.GetAsync("/api/v1/admin/restaurants", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync("/api/v1/admin/restaurants", new { name = "Third", slug = "third", ownerId = app.OwnerId, timeZone = "Asia/Amman" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{app.RestaurantId}", new { name = "Renamed", timeZone = "Asia/Amman" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{app.RestaurantId}/numbering-mode", new { mode = "MANUAL" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.GetAsync("/api/v1/owner/restaurant", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync("/api/v1/owner/branding", new { primaryColor = "#123456", secondaryColor = "#654321", defaultLanguage = "En" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.GetAsync("/api/v1/owner/branches", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync($"/api/v1/owner/branches/{app.BranchId}/review-url", new { reviewUrl = "https://example.com/review", socialUrl = "https://example.org/social" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync($"/api/v1/owner/branches/{app.OtherBranchId}/review-url", new { reviewUrl = "https://example.com/review", socialUrl = "https://example.org/social" }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.PostAsJsonAsync($"/api/v1/owner/branches/{app.OtherBranchId}/reset-password", new { password = "Test2!xy" }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.PostAsJsonAsync($"/api/v1/owner/branches/{app.BranchId}/reset-password", new { password = "Test2!xy" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync("/api/v1/admin/branches", new { restaurantId = app.RestaurantId, name = "Second", login = "second", password = "Eight9!x" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        foreach (var action in new[] { "archive", "restore" }) { (await admin.PostAsync($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/{action}", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK); }
        (await admin.PostAsJsonAsync($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/reset-password", new { password = "ThirdPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        (await guest.GetAsync("/api/v1/public/tenants/aaa/branding", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync("/api/v1/owner/branding", new { primaryColor = "#123456", defaultLanguage = "Ar", kitchenScene = "SUSHI" }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await owner.PutAsJsonAsync("/api/v1/owner/branding", new { primaryColor = "#123456", defaultLanguage = "Ar", kitchenScene = "BAKERY" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var branding = JsonDocument.Parse(await (await guest.GetAsync("/api/v1/public/tenants/aaa/branding", ct)).Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data");
        branding.GetProperty("kitchenScene").GetString().ShouldBe("BAKERY");
        branding.GetProperty("logoUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        // The owner session is bound to its own restaurant's host, so another tenant's branding stays untouched.
        using var otherHost = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") });
        (await otherHost.GetAsync("/api/v1/public/tenants/bbb/branding", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonDocument.Parse(await (await otherHost.GetAsync("/api/v1/public/tenants/bbb/branding", ct)).Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data").GetProperty("kitchenScene").GetString().ShouldBe("GRILL");
        (await guest.GetAsync("/api/v1/public/tenants/bbb/branding", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        foreach (var action in new[] { "archive", "restore" }) { (await admin.PostAsync($"/api/v1/admin/restaurants/{app.OtherRestaurantId}/{action}", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK); }
    }

    // A 1x1 PNG: the smallest image the logo normalizer accepts.
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    [Fact]
    public async Task Admin_brands_any_restaurant_and_staff_cannot()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var admin = await app.ClientAsync("Admin", "admin", ct); using var owner = await app.ClientAsync("Owner", ct: ct);
        var path = $"/api/v1/admin/restaurants/{app.OtherRestaurantId}";
        (await admin.PutAsJsonAsync($"{path}/branding", new { primaryColor = "#E3263E", secondaryColor = "#F7E21A", defaultLanguage = "Ar", kitchenScene = "SUSHI" }, ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.PutAsJsonAsync($"{path}/branding", new { primaryColor = "#E3263E", secondaryColor = "#F7E21A", defaultLanguage = "Ar", kitchenScene = "JUICE" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"{path}/logo", new { content = Png }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{Guid.NewGuid()}/branding", new { primaryColor = "#e3263e" }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // The guest page of that restaurant now wears the admin's choices, logo included.
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://bbb.qubell.test") });
        var branding = JsonDocument.Parse(await (await guest.GetAsync("/api/v1/public/tenants/bbb/branding", ct)).Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data");
        branding.GetProperty("primaryColor").GetString().ShouldBe("#e3263e");
        branding.GetProperty("secondaryColor").GetString().ShouldBe("#f7e21a");
        branding.GetProperty("kitchenScene").GetString().ShouldBe("JUICE");
        var logoUrl = branding.GetProperty("logoUrl").GetString()!;
        (await guest.GetAsync(logoUrl, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var list = JsonDocument.Parse(await (await admin.GetAsync("/api/v1/admin/restaurants", ct)).Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data");
        list.EnumerateArray().Single(r => r.GetProperty("id").GetGuid() == app.OtherRestaurantId).GetProperty("logoUrl").GetString().ShouldBe(logoUrl);

        // Staff sessions never reach the admin paths, for their own restaurant or another.
        foreach (var id in new[] { app.RestaurantId, app.OtherRestaurantId })
        {
            (await owner.PutAsJsonAsync($"/api/v1/admin/restaurants/{id}/branding", new { primaryColor = "#000001" }, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await owner.PutAsJsonAsync($"/api/v1/admin/restaurants/{id}/logo", new { content = Png }, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        using var aaa = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        JsonDocument.Parse(await (await aaa.GetAsync("/api/v1/public/tenants/aaa/branding", ct)).Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data").GetProperty("primaryColor").ValueKind.ShouldBe(JsonValueKind.Null);
    }
}
