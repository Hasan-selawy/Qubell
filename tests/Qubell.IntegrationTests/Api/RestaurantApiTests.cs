using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class RestaurantApiTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Management_journey_and_tenant_isolation()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var admin = await app.ClientAsync("Admin", "admin", ct); using var owner = await app.ClientAsync("Owner", ct: ct);
        (await admin.GetAsync("/api/v1/admin/owners", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = await admin.PostAsJsonAsync("/api/v1/admin/owners", new { login = "newowner", name = "New Owner", password = "GoodPassword123!" }, ct); created.StatusCode.ShouldBe(HttpStatusCode.OK);
        var uid = JsonDocument.Parse(await created.Content.ReadAsStringAsync(ct)).RootElement.GetProperty("data").GetProperty("id").GetGuid();
        (await admin.PostAsJsonAsync($"/api/v1/admin/owners/{uid}/reset-password", new { password = "NewPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsync($"/api/v1/admin/owners/{uid}/disable", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.GetAsync("/api/v1/admin/restaurants", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync("/api/v1/admin/restaurants", new { name = "Third", slug = "third", ownerId = app.OwnerId, timeZone = "Asia/Amman" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{app.RestaurantId}", new { name = "Renamed", timeZone = "Asia/Amman" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PutAsJsonAsync($"/api/v1/admin/restaurants/{app.RestaurantId}/numbering-mode", new { mode = "MANUAL" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.GetAsync("/api/v1/owner/restaurant", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync("/api/v1/owner/branding", new { primaryColor = "#123456", secondaryColor = "#654321", defaultLanguage = "En" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.GetAsync("/api/v1/owner/branches", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync($"/api/v1/owner/branches/{app.BranchId}/review-url", new { reviewUrl = "https://example.com/review" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await owner.PutAsJsonAsync($"/api/v1/owner/branches/{app.OtherBranchId}/review-url", new { reviewUrl = "https://example.com/review" }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.PostAsJsonAsync($"/api/v1/owner/branches/{app.OtherBranchId}/reset-password", new { password = "NewPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await owner.PostAsJsonAsync($"/api/v1/owner/branches/{app.BranchId}/reset-password", new { password = "NewPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync("/api/v1/admin/branches", new { restaurantId = app.RestaurantId, name = "Second", login = "second", password = "GoodPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        foreach (var action in new[] { "archive", "restore" }) { (await admin.PostAsync($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/{action}", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK); }
        (await admin.PostAsJsonAsync($"/api/v1/admin/branches/{app.RestaurantId}/{app.BranchId}/reset-password", new { password = "ThirdPassword123!" }, ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://aaa.qubell.test") });
        (await guest.GetAsync("/api/v1/public/tenants/aaa/branding", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await guest.GetAsync("/api/v1/public/tenants/bbb/branding", ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        foreach (var action in new[] { "archive", "restore" }) { (await admin.PostAsync($"/api/v1/admin/restaurants/{app.OtherRestaurantId}/{action}", null, ct)).StatusCode.ShouldBe(HttpStatusCode.OK); }
    }
}
