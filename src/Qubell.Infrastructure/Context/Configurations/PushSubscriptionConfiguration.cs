using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("push_subscriptions", t =>
        {
            t.HasCheckConstraint(
                "ck_push_subscriptions_endpoint",
                "char_length(endpoint) <= 2048 and endpoint ~ '^https://'");
            t.HasCheckConstraint(
                "ck_push_subscriptions_p256dh",
                "p256dh ~ '^[A-Za-z0-9_-]{86,88}$'");
            t.HasCheckConstraint(
                "ck_push_subscriptions_auth",
                "auth ~ '^[A-Za-z0-9_-]{22,24}$'");
            t.HasCheckConstraint("ck_push_subscriptions_language", "language in ('ar', 'en')");
        });
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Language).HasDefaultValue(Language.Ar);
        builder.Property(s => s.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(s => s.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(s => new { s.OrderId, s.Endpoint }).IsUnique();
        builder.HasIndex(s => s.ExpiresAt);
        builder.HasIndex(s => s.GuestLinkId);

        builder.HasOne<Order>().WithMany()
            .HasForeignKey(s => new { s.OrderId, s.RestaurantId, s.BranchId })
            .HasPrincipalKey(o => new { o.Id, o.RestaurantId, o.BranchId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<GuestLink>().WithMany().HasForeignKey(s => s.GuestLinkId).OnDelete(DeleteBehavior.Cascade);
    }
}
