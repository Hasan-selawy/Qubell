using Qubell.TestSupport;
using Xunit;

namespace Qubell.IntegrationTests.Database;

/// <summary>xunit.v3 assembly fixture wrapper so TestSupport need not reference xunit packages.</summary>
public sealed class PostgresAssemblyFixture : IAsyncLifetime
{
    public PostgresFixture Postgres { get; } = new();

    public ValueTask InitializeAsync() => new(Postgres.InitializeAsync());

    public ValueTask DisposeAsync() => Postgres.DisposeAsync();
}
