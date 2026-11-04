using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Qubell.Infrastructure.Abstractions;

namespace Qubell.Infrastructure.Context;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<QubellDbContext>
{
    public QubellDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<QubellDbContext>()
            .UseNpgsql("Host=localhost;Database=qubell;Username=qubell_owner;Password=qubell_owner")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new QubellDbContext(options, new NullCurrentTenant());
    }
}
