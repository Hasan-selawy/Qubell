using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qubell.Application;
using Qubell.Application.Services.Abstractions;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Guests;

public sealed class WorkerRegistrationTests
{
    [Fact]
    public void Workers_build_with_development_validation_without_HTTP_identity()
    {
        var services = new ServiceCollection(); services.AddLogging();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Qubell"] = "Host=localhost;Database=unused" }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddWorkerLayer(configuration);
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IOutboxDispatchService>().ShouldNotBeNull();
        scope.ServiceProvider.GetRequiredService<ICleanupService>().ShouldNotBeNull();
    }
}
