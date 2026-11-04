using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class NotificationOutboxItemConfiguration : IEntityTypeConfiguration<NotificationOutboxItem>
{
    public void Configure(EntityTypeBuilder<NotificationOutboxItem> builder)
    {
        builder.ToTable("notification_outbox", t =>
        {
            t.HasCheckConstraint("ck_notification_outbox_topic", "topic in ('ORDER_READY')");
            t.HasCheckConstraint(
                "ck_notification_outbox_status",
                "status in ('PENDING', 'PROCESSING', 'SENT', 'FAILED', 'EXPIRED')");
            t.HasCheckConstraint("ck_notification_outbox_attempts", "attempts >= 0");
            t.HasCheckConstraint("ck_notification_outbox_revision", "order_revision >= 0");
            t.HasCheckConstraint(
                "ck_notification_outbox_last_error",
                "last_error is null or char_length(last_error) <= 500");
        });
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.Property(n => n.Payload).HasColumnType("jsonb");
        builder.Property(n => n.Status).HasDefaultValue(OutboxStatus.Pending);
        builder.Property(n => n.Attempts).HasDefaultValue(0);
        builder.Property(n => n.OrderRevision).HasDefaultValue(0L);
        builder.Property(n => n.AvailableAt).HasDefaultValueSql("now()");
        builder.Property(n => n.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(n => n.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(n => n.AvailableAt)
            .HasDatabaseName("ix_notification_outbox_pending")
            .HasFilter("status = 'PENDING'");

        builder.HasOne<Order>().WithMany()
            .HasForeignKey(n => new { n.OrderId, n.RestaurantId, n.BranchId })
            .HasPrincipalKey(o => new { o.Id, o.RestaurantId, o.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
