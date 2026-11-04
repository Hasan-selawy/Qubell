using Microsoft.EntityFrameworkCore;
using Npgsql;
using Qubell.Infrastructure.Abstractions;
using Qubell.Infrastructure.Context;
using Testcontainers.PostgreSql;

namespace Qubell.TestSupport;

/// <summary>
/// One PostgreSQL 18 container. Schema is migrated once into a template database;
/// each consumer clones it with <see cref="CreateDatabaseAsync"/>.
/// </summary>
public sealed class PostgresFixture : IAsyncDisposable
{
    private const string TemplateName = "qubell_template";

    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:18.6-alpine").Build();

    private bool _started;

    public async Task InitializeAsync()
    {
        if (_started)
        {
            return;
        }

        await _container.StartAsync();

        await using (var admin = new NpgsqlConnection(_container.GetConnectionString()))
        {
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {TemplateName}", admin);
            await create.ExecuteNonQueryAsync();
        }

        var options = new DbContextOptionsBuilder<QubellDbContext>()
            .UseNpgsql(ConnectionStringFor(TemplateName))
            .UseSnakeCaseNamingConvention()
            .Options;

        await using (var context = new QubellDbContext(options, new NullCurrentTenant()))
        {
            await context.Database.MigrateAsync();
        }

        NpgsqlConnection.ClearAllPools();
        _started = true;
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public async Task<string> CreateDatabaseAsync()
    {
        await InitializeAsync();
        var name = $"qubell_{Guid.NewGuid():N}";
        await using var admin = new NpgsqlConnection(_container.GetConnectionString());
        await admin.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {name} TEMPLATE {TemplateName}", admin);
        await create.ExecuteNonQueryAsync();
        return ConnectionStringFor(name);
    }

    public static QubellDbContext CreateDbContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<QubellDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;
        return new QubellDbContext(options, new NullCurrentTenant());
    }

    private string ConnectionStringFor(string database) =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = database,
            Pooling = true,
        }.ConnectionString;
}
