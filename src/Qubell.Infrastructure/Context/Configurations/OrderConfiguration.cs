using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", t =>
        {
            t.HasCheckConstraint("ck_orders_number", "number > 0");
            t.HasCheckConstraint("ck_orders_revision", "revision >= 0");
            t.HasCheckConstraint("ck_orders_run", "run > 0");
            t.HasCheckConstraint("ck_orders_status", "status in ('PREPARING', 'READY', 'COLLECTED', 'CANCELLED')");
            t.HasCheckConstraint(
                "ck_orders_status_timestamps",
                "(status = 'PREPARING' and ready_at is null and collected_at is null and cancelled_at is null) "
                + "or (status = 'READY' and ready_at is not null and collected_at is null and cancelled_at is null) "
                + "or (status = 'COLLECTED' and ready_at is not null and collected_at is not null and cancelled_at is null) "
                + "or (status = 'CANCELLED' and collected_at is null and cancelled_at is not null)");
            t.HasCheckConstraint(
                "ck_orders_timestamp_order",
                "(ready_at is null or created_at <= ready_at) and (collected_at is null or ready_at <= collected_at) "
                + "and (cancelled_at is null or (created_at <= cancelled_at and (ready_at is null or ready_at <= cancelled_at)))");
        });
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Status).HasDefaultValue(OrderStatus.Preparing);
        builder.Property(o => o.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(o => o.UpdatedAt).HasDefaultValueSql("now()");
        builder.Property(o => o.QueueSequence).ValueGeneratedNever();
        builder.Property(o => o.Revision).HasDefaultValue(0L).IsConcurrencyToken();
        builder.Property(o => o.Run).HasDefaultValue(1L);

        builder.HasAlternateKey(o => new { o.Id, o.RestaurantId, o.BranchId })
            .HasName("uq_orders_id_restaurant_id_branch_id");

        builder.HasIndex(o => new { o.BranchId, o.Run, o.Number })
            .IsUnique()
            .HasDatabaseName("ux_orders_branch_run_number");
        builder.HasIndex(o => new { o.BranchId, o.CreationRequestId })
            .IsUnique()
            .HasDatabaseName("ux_orders_branch_creation_request_id");
        builder.HasIndex(o => new { o.BranchId, o.Number })
            .IsUnique()
            .HasDatabaseName("ux_orders_branch_active_number")
            .HasFilter("status in ('PREPARING', 'READY')");
        builder.HasIndex(o => new { o.BranchId, o.QueueSequence })
            .HasDatabaseName("ix_orders_active_queue")
            .HasFilter("status in ('PREPARING', 'READY')");
        builder.HasIndex(o => new { o.BranchId, o.Run, o.CreatedAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_orders_branch_unclaimed")
            .HasFilter("branch_claimed_at is null and status in ('PREPARING', 'READY')");
        builder.HasIndex(o => new { o.BranchId, o.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_orders_history")
            .HasFilter("status in ('COLLECTED', 'CANCELLED')");
        builder.HasIndex(o => new { o.RestaurantId, o.CreatedAt })
            .HasDatabaseName("ix_orders_restaurant_created_at");

        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(o => new { o.RestaurantId, o.BranchId })
            .HasPrincipalKey(b => new { b.RestaurantId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
