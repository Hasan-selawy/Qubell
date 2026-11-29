using Microsoft.EntityFrameworkCore;
using Npgsql;
using Qubell.Infrastructure.Context;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.TestSupport;
using Shouldly;
using Xunit;

namespace Qubell.IntegrationTests.Database;

public sealed class ConstraintTests(PostgresAssemblyFixture fixture) : IAsyncLifetime
{
    private string _connectionString = null!;
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _connectionString = await fixture.Postgres.CreateDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Migration_Applies_To_Postgres18()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var pending = await db.Database.GetPendingMigrationsAsync(Ct);
        pending.ShouldBeEmpty();

        var applied = await db.Database.GetAppliedMigrationsAsync(Ct);
        applied.ShouldContain(m => m.Contains("InitialCreate", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Branch_claim_column_is_nullable_and_has_a_partial_index()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var applied = await db.Database.GetAppliedMigrationsAsync(Ct);
        applied.ShouldContain(m => m.EndsWith("_AddOrderBranchClaim", StringComparison.Ordinal));
        var nullable = await db.Database.SqlQuery<string>($"""
            SELECT is_nullable AS "Value" FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name = 'orders' AND column_name = 'branch_claimed_at'
                AND data_type = 'timestamp with time zone'
            """).SingleAsync(Ct);
        nullable.ShouldBe("YES");
        var index = await db.Database.SqlQuery<string>($"""
            SELECT indexdef AS "Value" FROM pg_indexes
            WHERE schemaname = 'public' AND tablename = 'orders' AND indexname = 'ix_orders_branch_unclaimed'
            """).SingleAsync(Ct);
        index.ShouldContain("(branch_id, run, created_at DESC)");
        index.ShouldContain("branch_claimed_at IS NULL");
    }

    [Fact]
    public async Task Restaurant_Slug_Must_Match_Pattern_And_Be_Lowercase()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var restaurant = ValidRestaurant();
        restaurant.Slug = "Invalid_Slug";
        db.Restaurants.Add(restaurant);

        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ex.InnerException.ShouldBeOfType<PostgresException>();
    }

    [Fact]
    public async Task Restaurant_Slug_Is_Unique()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        db.Restaurants.Add(ValidRestaurant(slug: "corner-grill"));
        await db.SaveChangesAsync(Ct);

        db.Restaurants.Add(ValidRestaurant(slug: "corner-grill"));
        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ex.InnerException.ShouldBeOfType<PostgresException>();
    }

    [Fact]
    public async Task Order_Status_Timestamps_Must_Match_Status()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var (restaurant, branch) = await SeedBranchAsync(db);

        var order = ValidOrder(restaurant.Id, branch.Id);
        order.Status = OrderStatus.Ready;
        order.ReadyAt = null;
        db.Orders.Add(order);

        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ((PostgresException)ex.InnerException!).ConstraintName.ShouldBe("ck_orders_status_timestamps");
    }

    [Fact]
    public async Task Order_Branch_Run_Number_Is_Unique()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var (restaurant, branch) = await SeedBranchAsync(db);

        db.Orders.Add(ValidOrder(restaurant.Id, branch.Id, number: 7, sequence: 1));
        await db.SaveChangesAsync(Ct);

        db.Orders.Add(ValidOrder(restaurant.Id, branch.Id, number: 7, sequence: 2));
        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ex.InnerException.ShouldBeOfType<PostgresException>();
    }

    [Fact]
    public async Task Active_Order_Number_Is_Unique_Per_Branch()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var (restaurant, branch) = await SeedBranchAsync(db);

        var first = ValidOrder(restaurant.Id, branch.Id, number: 3, sequence: 1, run: 1);
        first.Status = OrderStatus.Collected;
        first.ReadyAt = first.CreatedAt.AddMinutes(1);
        first.CollectedAt = first.CreatedAt.AddMinutes(2);
        db.Orders.Add(first);
        await db.SaveChangesAsync(Ct);

        var active = ValidOrder(restaurant.Id, branch.Id, number: 3, sequence: 2, run: 2);
        db.Orders.Add(active);
        await db.SaveChangesAsync(Ct);

        var duplicateActive = ValidOrder(restaurant.Id, branch.Id, number: 3, sequence: 3, run: 3);
        db.Orders.Add(duplicateActive);
        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ex.InnerException.ShouldBeOfType<PostgresException>();
    }

    [Fact]
    public async Task Creation_Request_Id_Is_Unique_Per_Branch()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var (restaurant, branch) = await SeedBranchAsync(db);
        var requestId = Guid.CreateVersion7();

        db.Orders.Add(ValidOrder(restaurant.Id, branch.Id, number: 1, sequence: 1, requestId: requestId));
        await db.SaveChangesAsync(Ct);

        db.Orders.Add(ValidOrder(restaurant.Id, branch.Id, number: 2, sequence: 2, requestId: requestId));
        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ex.InnerException.ShouldBeOfType<PostgresException>();
    }

    [Fact]
    public async Task Push_Subscription_Order_Endpoint_Is_Unique()
    {
        await using var db = PostgresFixture.CreateDbContext(_connectionString);
        var (restaurant, branch) = await SeedBranchAsync(db);
        var order = ValidOrder(restaurant.Id, branch.Id, number: 1, sequence: 1);
        db.Orders.Add(order);
        await db.SaveChangesAsync(Ct);

        var link = new GuestLink
        {
            Id = Guid.CreateVersion7(),
            OrderId = order.Id,
            TokenHash = new byte[32],
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(24),
        };
        db.GuestLinks.Add(link);
        await db.SaveChangesAsync(Ct);

        var endpoint = "https://push.example/endpoint-a";
        db.PushSubscriptions.Add(ValidPushSubscription(order, link.Id, endpoint));
        await db.SaveChangesAsync(Ct);

        db.PushSubscriptions.Add(ValidPushSubscription(order, link.Id, endpoint));
        var ex = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
        ex.InnerException.ShouldBeOfType<PostgresException>();
    }

    [Fact]
    public async Task Restaurant_Order_Numbering_Mode_Check_Rejects_Invalid()
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(Ct);
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO restaurants (id, name, slug, time_zone, default_language, order_numbering_mode, created_at, updated_at)
            VALUES ($1, 'X', 'bad-mode-rest', 'UTC', 'ar', 'INVALID', now(), now())
            """,
            connection);
        cmd.Parameters.AddWithValue(Guid.CreateVersion7());

        var ex = await Should.ThrowAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync(Ct));
        ex.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
    }

    [Fact]
    public async Task Restaurant_Order_Numbering_Mode_Defaults_To_Auto()
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(Ct);
        await using var cmd = new NpgsqlCommand(
            """
            INSERT INTO restaurants (id, name, slug, time_zone, default_language, created_at, updated_at)
            VALUES ($1, 'Auto Default', 'auto-default', 'UTC', 'ar', now(), now())
            RETURNING order_numbering_mode
            """,
            connection);
        cmd.Parameters.AddWithValue(Guid.CreateVersion7());

        var mode = (string)(await cmd.ExecuteScalarAsync(Ct))!;
        mode.ShouldBe("AUTO");
    }

    private static async Task<(Restaurant Restaurant, Branch Branch)> SeedBranchAsync(QubellDbContext db)
    {
        var restaurant = ValidRestaurant();
        db.Restaurants.Add(restaurant);
        var branch = new Branch
        {
            Id = Guid.CreateVersion7(),
            RestaurantId = restaurant.Id,
            Name = "Main",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Branches.Add(branch);
        db.BranchCounters.Add(new BranchCounter { BranchId = branch.Id, Run = 1, LastNumber = 0 });
        await db.SaveChangesAsync(Ct);
        return (restaurant, branch);
    }

    private static Restaurant ValidRestaurant(string slug = "corner-grill") => new()
    {
        Id = Guid.CreateVersion7(),
        Name = "Corner Grill",
        Slug = slug,
        TimeZone = "Asia/Riyadh",
        DefaultLanguage = Language.Ar,
        OrderNumberingMode = OrderNumberingMode.Auto,
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow,
    };

    private static Order ValidOrder(
        Guid restaurantId,
        Guid branchId,
        int number = 1,
        long sequence = 1,
        long run = 1,
        Guid? requestId = null) => new()
        {
            Id = Guid.CreateVersion7(),
            RestaurantId = restaurantId,
            BranchId = branchId,
            Run = run,
            Number = number,
            Status = OrderStatus.Preparing,
            Revision = 0,
            QueueSequence = sequence,
            CreationRequestId = requestId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };

    private static PushSubscription ValidPushSubscription(Order order, Guid guestLinkId, string endpoint) => new()
    {
        Id = Guid.CreateVersion7(),
        OrderId = order.Id,
        GuestLinkId = guestLinkId,
        RestaurantId = order.RestaurantId,
        BranchId = order.BranchId,
        Endpoint = endpoint,
        P256dh = new string('A', 86),
        Auth = new string('B', 22),
        Language = Language.En,
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow,
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
    };
}
