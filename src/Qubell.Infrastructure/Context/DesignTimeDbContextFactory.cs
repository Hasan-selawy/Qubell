using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Qubell.Infrastructure.Abstractions;

namespace Qubell.Infrastructure.Context;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<QubellDbContext>
{
    /// <summary>
    /// Prefer ConnectionStrings__QubellMigrations (or ConnectionStrings__Qubell).
    /// Falls back to a local passwordless-style placeholder host only for design-time tooling.
    /// </summary>
    public QubellDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__QubellMigrations")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Qubell")
            ?? "Host=localhost;Database=qubell;Username=qubell_owner;Password=DEV_ONLY_set_ConnectionStrings__QubellMigrations";

        var options = new DbContextOptionsBuilder<QubellDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new QubellDbContext(options, new NullCurrentTenant());
    }
}
