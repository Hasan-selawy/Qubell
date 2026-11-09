using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Infrastructure;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Seed;
using Shouldly;
using Xunit;
namespace Qubell.IntegrationTests.Api;

public sealed class AdminBootstrapTests(Database.PostgresAssemblyFixture postgres)
{
    [Fact]
    public async Task Operator_can_bootstrap_admin_with_email_and_password_only()
    {
        var ct = TestContext.Current.CancellationToken; var connection = await postgres.Postgres.CreateDatabaseAsync();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Qubell"] = connection, ["Admin:Email"] = "bootstrap@example.test", ["Admin:Password"] = "GoodPassword123!" }).Build();
        var services = new ServiceCollection(); services.AddLogging(); services.AddSingleton<IConfiguration>(configuration); services.AddInfrastructureLayer(configuration);
        await using var provider = services.BuildServiceProvider(); await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AdminBootstrapper>().RunAsync(ct);
        var db = scope.ServiceProvider.GetRequiredService<QubellDbContext>(); var user = await db.Users.SingleAsync(ct); user.TwoFactorEnabled.ShouldBeFalse();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(); (await users.GetAuthenticatorKeyAsync(user)).ShouldBeNull();
        await scope.ServiceProvider.GetRequiredService<AdminBootstrapper>().RunAsync(ct); (await db.Users.CountAsync(ct)).ShouldBe(1);
        await using var factory = new ApiFactory(connection);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://admin.qubell.test"), AllowAutoRedirect = false });
        await AccountApiTests.PrepareAsync(client, ct);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "bootstrap@example.test", password = "GoodPassword123!" }, ct);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    }
}
