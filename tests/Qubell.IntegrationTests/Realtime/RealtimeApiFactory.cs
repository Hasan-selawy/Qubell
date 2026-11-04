using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Qubell.Infrastructure.Integrations.WebPush.Abstractions;

namespace Qubell.IntegrationTests.Realtime;

public sealed class RealtimeApiFactory(string connectionString, FakeWebPushSender push) : WebApplicationFactory<Program>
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
            services.AddSingleton<IWebPushSender>(push);
        });
    }
}
