using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Shared.Common;
using Shouldly;
using Xunit;

namespace Qubell.IntegrationTests.Api;

public sealed class SingleHostTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Admin_cashier_and_guest_share_one_host_with_isolated_scopes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var seed = await ApiTestContext.CreateAsync(postgres, ct);
        await using var factory = seed.Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?> { ["App:SingleHost"] = "true" })));
        using var admin = factory.CreateClient(new() { BaseAddress = new Uri("https://qubell.test") });
        using var cashier = factory.CreateClient(new() { BaseAddress = new Uri("https://qubell.test") });
        using var guest = factory.CreateClient(new() { BaseAddress = new Uri("https://qubell.test") });

        await SignInAsync(admin, "/admin", "admin", ct);
        using var restaurants = await admin.GetAsync("/admin/api/v1/admin/restaurants", ct);
        restaurants.StatusCode.ShouldBe(HttpStatusCode.OK);

        const string scope = "/r/aaa";
        await SignInAsync(cashier, scope, "counter", ct);
        using var wrongTenant = await cashier.GetAsync("/r/bbb/api/v1/counter/orders/active", ct);
        wrongTenant.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var wrongRole = await cashier.GetAsync("/admin/api/v1/admin/restaurants", ct);
        wrongRole.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var active = await cashier.GetAsync(scope + "/api/v1/counter/orders/active", ct);
        active.StatusCode.ShouldBe(HttpStatusCode.OK);

        await AccountApiTests.PrepareAsync(cashier, ct, scope);
        using var create = new HttpRequestMessage(HttpMethod.Post, scope + "/api/v1/counter/orders")
        {
            Content = JsonContent.Create(new CreateOrderRequest(null)),
        };
        create.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        using var created = await cashier.SendAsync(create, ct);
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        var order = (await created.Content.ReadFromJsonAsync<ResponseModel<CreatedOrderResponse>>(ct))!.Data!;
        order.GuestUrl!.ShouldStartWith("https://qubell.test/r/aaa/o/");

        var qr = await admin.GetFromJsonAsync<ResponseModel<QrResponse>>($"/admin/api/v1/admin/branches/{seed.RestaurantId}/{seed.BranchId}/qr", ct);
        qr!.Data!.GuestUrl.ShouldBe($"https://qubell.test/r/aaa/b/{seed.BranchId}");
        var latest = $"/api/v1/guest/branches/{seed.BranchId}/latest";
        await AccountApiTests.PrepareAsync(guest, ct, "/r/bbb");
        using var wrongBranch = await guest.PostAsync("/r/bbb" + latest, null, ct);
        wrongBranch.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await AccountApiTests.PrepareAsync(guest, ct, scope);
        using var claim = await guest.PostAsync(scope + latest, null, ct);
        claim.StatusCode.ShouldBe(HttpStatusCode.OK);
        var link = (await claim.Content.ReadFromJsonAsync<ResponseModel<BranchLookupResponse>>(ct))!.Data!;
        link.GuestUrl.ShouldStartWith("https://qubell.test/r/aaa/o/");
        var token = new Uri(link.GuestUrl).Segments[^1];
        var claimed = await guest.GetFromJsonAsync<ResponseModel<GuestResponse>>($"{scope}/api/v1/guest/orders/{token}", ct);
        claimed!.Data!.OrderId.ShouldBe(order.Order.Id);
        using var replay = await guest.GetAsync($"/r/bbb/api/v1/guest/orders/{token}", ct);
        replay.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static async Task SignInAsync(HttpClient client, string scope, string identifier, CancellationToken ct)
    {
        await AccountApiTests.PrepareAsync(client, ct, scope);
        using var response = await client.PostAsJsonAsync(scope + "/api/v1/auth/login", new { identifier, password = "GoodPassword123!" }, ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
