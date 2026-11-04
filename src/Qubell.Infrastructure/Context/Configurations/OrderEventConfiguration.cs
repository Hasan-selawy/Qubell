using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> builder)
    {
        builder.ToTable("order_events", t =>
        {
            t.HasCheckConstraint(
                "ck_order_events_type",
                "type in ('ORDER_CREATED', 'ORDER_STATUS_CHANGED', 'ORDER_READY_UNDONE', 'ORDER_COLLECTION_UNDONE', 'ORDER_CANCELLED')");
            t.HasCheckConstraint("ck_order_events_revision", "order_revision >= 0");
            t.HasCheckConstraint(
                "ck_order_events_from_status",
                "from_status is null or from_status in ('PREPARING', 'READY', 'COLLECTED', 'CANCELLED')");
            t.HasCheckConstraint(
                "ck_order_events_to_status",
                "to_status in ('PREPARING', 'READY', 'COLLECTED', 'CANCELLED')");
            t.HasCheckConstraint("ck_order_events_actor", "actor in ('BRANCH_ACCOUNT', 'SYSTEM')");
        });
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityAlwaysColumn();
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(e => e.OrderRevision).HasDefaultValue(0L);
        builder.HasIndex(e => new { e.OrderId, e.Id });
        builder.HasIndex(e => new { e.RestaurantId, e.CreatedAt });
        builder.HasOne<Order>().WithMany()
            .HasForeignKey(e => new { e.OrderId, e.RestaurantId, e.BranchId })
            .HasPrincipalKey(o => new { o.Id, o.RestaurantId, o.BranchId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
