using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class PushDeliveryConfiguration : IEntityTypeConfiguration<PushDelivery>
{
    public void Configure(EntityTypeBuilder<PushDelivery> builder)
    {
        builder.ToTable("push_deliveries", t =>
        {
            t.HasCheckConstraint(
                "ck_push_deliveries_status",
                "status in ('QUEUED', 'ACCEPTED', 'FAILED', 'EXPIRED')");
            t.HasCheckConstraint(
                "ck_push_deliveries_push_status_code",
                "push_status_code is null or push_status_code between 100 and 599");
            t.HasCheckConstraint(
                "ck_push_deliveries_last_error",
                "last_error is null or char_length(last_error) <= 500");
        });
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).UseIdentityAlwaysColumn();
        builder.Property(d => d.Status).HasDefaultValue(DeliveryStatus.Queued);
        builder.Property(d => d.Attempts).HasDefaultValue(0);
        builder.Property(d => d.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(d => d.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(d => new { d.OutboxId, d.SubscriptionId }).IsUnique();
        builder.HasIndex(d => d.SubscriptionId);

        builder.HasOne<NotificationOutboxItem>().WithMany()
            .HasForeignKey(d => d.OutboxId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PushSubscription>().WithMany()
            .HasForeignKey(d => d.SubscriptionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
