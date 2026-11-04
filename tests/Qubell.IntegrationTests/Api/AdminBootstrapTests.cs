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
    public async Task Operator_can_bootstrap_admin_with_authenticator()
    {
        var ct = TestContext.Current.CancellationToken; var connection = await postgres.Postgres.CreateDatabaseAsync();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Qubell"] = connection, ["Admin:Email"] = "bootstrap@example.test", ["Admin:Password"] = "GoodPassword123!", ["Admin:AuthenticatorKey"] = new string('A', 32) }).Build();
        var services = new ServiceCollection(); services.AddLogging(); services.AddSingleton<IConfiguration>(configuration); services.AddInfrastructureLayer(configuration);
        await using var provider = services.BuildServiceProvider(); await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AdminBootstrapper>().RunAsync(ct);
        var db = scope.ServiceProvider.GetRequiredService<QubellDbContext>(); var user = await db.Users.SingleAsync(ct); user.TwoFactorEnabled.ShouldBeTrue();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(); (await users.GetAuthenticatorKeyAsync(user)).ShouldBe(new string('A', 32));
        await scope.ServiceProvider.GetRequiredService<AdminBootstrapper>().RunAsync(ct); (await db.Users.CountAsync(ct)).ShouldBe(1);
    }
}
