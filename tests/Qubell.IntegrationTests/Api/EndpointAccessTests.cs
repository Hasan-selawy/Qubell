using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class EndpointAccessTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Every_protected_endpoint_rejects_a_session_from_another_tenant()
    {
        var ct = TestContext.Current.CancellationToken; await using var app = await ApiTestContext.CreateAsync(postgres, ct);
        using var owner = await app.ClientAsync("Owner", "bbb", ct); using var counter = await app.ClientAsync("Branch", "bbb", ct);
        string id = app.BranchId.ToString();
        foreach (var route in new[] { "GET owner/restaurant", "PUT owner/branding", "PUT owner/logo", "GET owner/branches", $"PUT owner/branches/{id}/review-url", $"POST owner/branches/{id}/reset-password", "GET owner/orders", "GET owner/reports", "GET owner/reports.csv" })
        { using var response = await SendAsync(owner, route, ct); response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, route); }
        foreach (var route in new[] { "GET counter/orders/active", "GET counter/orders/history", "POST counter/orders", $"GET counter/orders/{id}/qr", $"POST counter/orders/{id}/ready", $"POST counter/orders/{id}/undo-ready", $"POST counter/orders/{id}/collect", $"POST counter/orders/{id}/undo-collect", $"POST counter/orders/{id}/cancel", "POST counter/runs/reset", "POST counter/runs/next-number" })
        { using var response = await SendAsync(counter, route, ct); response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, route); }
        using var guest = app.Factory.CreateClient(new() { BaseAddress = new Uri("https://admin.qubell.test") }); await AccountApiTests.PrepareAsync(guest, ct);
        foreach (var route in new[] { "GET admin/owners", "POST admin/owners", $"POST admin/owners/{id}/reset-password", $"POST admin/owners/{id}/disable", "GET admin/restaurants", "POST admin/restaurants", $"PUT admin/restaurants/{id}", $"POST admin/restaurants/{id}/archive", $"POST admin/restaurants/{id}/restore", $"PUT admin/restaurants/{id}/numbering-mode", $"PUT admin/restaurants/{id}/branding", $"PUT admin/restaurants/{id}/logo", "POST admin/branches", $"POST admin/branches/{id}/{id}/archive", $"POST admin/branches/{id}/{id}/restore", $"POST admin/branches/{id}/{id}/reset-password" })
        { using var response = await SendAsync(guest, route, ct); response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, route); }
    }
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string route, CancellationToken ct)
    {
        var parts = route.Split(' ', 2); using var request = new HttpRequestMessage(new HttpMethod(parts[0]), "/api/v1/" + parts[1]); if (parts[0] != "GET") { request.Content = JsonContent.Create(new { }); }
        return await client.SendAsync(request, ct);
    }
}
