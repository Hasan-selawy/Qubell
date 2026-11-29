using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Qubell.Infrastructure.Abstractions;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Context;

public sealed class QubellDbContext(
    DbContextOptions<QubellDbContext> options,
    ICurrentTenant currentTenant)
    : IdentityUserContext<AppUser, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();

    public DbSet<RestaurantOwner> RestaurantOwners => Set<RestaurantOwner>();

    public DbSet<RestaurantLogo> RestaurantLogos => Set<RestaurantLogo>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<BranchAccount> BranchAccounts => Set<BranchAccount>();

    public DbSet<BranchCounter> BranchCounters => Set<BranchCounter>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderEvent> OrderEvents => Set<OrderEvent>();

    public DbSet<GuestLink> GuestLinks => Set<GuestLink>();

    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();

    public DbSet<NotificationOutboxItem> NotificationOutbox => Set<NotificationOutboxItem>();

    public DbSet<PushDelivery> PushDeliveries => Set<PushDelivery>();

    public DbSet<LoginThrottle> LoginThrottles => Set<LoginThrottle>();

    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<AccountKind>().HaveConversion<EnumTextConverter<AccountKind>>();
        configurationBuilder.Properties<OrderStatus>().HaveConversion<EnumTextConverter<OrderStatus>>();
        configurationBuilder.Properties<OrderEventType>().HaveConversion<EnumTextConverter<OrderEventType>>();
        configurationBuilder.Properties<EventActor>().HaveConversion<EnumTextConverter<EventActor>>();
        configurationBuilder.Properties<OutboxTopic>().HaveConversion<EnumTextConverter<OutboxTopic>>();
        configurationBuilder.Properties<OutboxStatus>().HaveConversion<EnumTextConverter<OutboxStatus>>();
        configurationBuilder.Properties<DeliveryStatus>().HaveConversion<EnumTextConverter<DeliveryStatus>>();
        configurationBuilder.Properties<OrderNumberingMode>().HaveConversion<EnumTextConverter<OrderNumberingMode>>();
        configurationBuilder.Properties<KitchenScene>().HaveConversion<EnumTextConverter<KitchenScene>>();
        configurationBuilder.Properties<Language>().HaveConversion<LanguageConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        foreach (var entity in builder.Model.GetEntityTypes()
                     .Where(e => e.GetTableName()?.StartsWith("AspNet", StringComparison.Ordinal) == true))
        {
            var name = entity.GetTableName()!;
            entity.SetTableName(name switch
            {
                "AspNetUsers" => "users",
                "AspNetUserTokens" => "user_tokens",
                "AspNetUserClaims" => "user_claims",
                "AspNetUserLogins" => "user_logins",
                _ => Regex.Replace(name, "(?<!^)([A-Z])", "_$1").ToLowerInvariant(),
            });
        }

        builder.ApplyConfigurationsFromAssembly(typeof(QubellDbContext).Assembly);
        builder.HasSequence<long>("order_queue_seq");

        ApplyTenantFilters(builder);
    }

    private void ApplyTenantFilters(ModelBuilder builder)
    {
        builder.Entity<Restaurant>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.Id == currentTenant.RestaurantId);
        builder.Entity<RestaurantOwner>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<RestaurantLogo>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<Branch>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<BranchAccount>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<Order>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<OrderEvent>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<PushSubscription>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<NotificationOutboxItem>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.RestaurantId == currentTenant.RestaurantId);
        // No restaurant_id column (§4.2); scope through the filtered parent.
        builder.Entity<GuestLink>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.Order.RestaurantId == currentTenant.RestaurantId);
        builder.Entity<PushDelivery>().HasQueryFilter(
            e => currentTenant.BypassTenantFilter || e.Outbox.RestaurantId == currentTenant.RestaurantId);
    }
}
