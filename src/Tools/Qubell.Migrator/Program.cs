using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Qubell.Infrastructure;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Seed;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddEnvironmentVariables();

// Migrator uses the owner role connection string.
var migrationsConnection = builder.Configuration.GetConnectionString("QubellMigrations")
    ?? builder.Configuration.GetConnectionString("Qubell");
if (string.IsNullOrWhiteSpace(migrationsConnection))
{
    throw new InvalidOperationException(
        "Connection string QubellMigrations is required (env ConnectionStrings__QubellMigrations or user-secrets).");
}

builder.Configuration["ConnectionStrings:Qubell"] = migrationsConnection;

builder.Services.AddInfrastructureLayer(builder.Configuration);

using var host = builder.Build();

await using (var scope = host.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QubellDbContext>();
    Console.WriteLine("Applying migrations.");
    await db.Database.MigrateAsync();
    Console.WriteLine("Migrations applied.");

    var bootstrapper = scope.ServiceProvider.GetRequiredService<AdminBootstrapper>();
    await bootstrapper.RunAsync();
    Console.WriteLine("Admin bootstrap finished.");
}

return 0;
