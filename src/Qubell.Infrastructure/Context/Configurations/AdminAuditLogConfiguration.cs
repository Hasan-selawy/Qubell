using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class AdminAuditLogConfiguration : IEntityTypeConfiguration<AdminAuditLog>
{
    public void Configure(EntityTypeBuilder<AdminAuditLog> builder)
    {
        builder.ToTable("admin_audit_logs", t =>
        {
            t.HasCheckConstraint("ck_admin_audit_logs_action", "char_length(btrim(action)) between 1 and 120");
            t.HasCheckConstraint(
                "ck_admin_audit_logs_entity_type",
                "char_length(btrim(entity_type)) between 1 and 120");
        });
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).UseIdentityAlwaysColumn();
        builder.Property(l => l.Action).HasMaxLength(120);
        builder.Property(l => l.EntityType).HasMaxLength(120);
        builder.Property(l => l.Data).HasColumnType("jsonb");
        builder.Property(l => l.CreatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(l => l.CreatedAt);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(l => l.ActorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
