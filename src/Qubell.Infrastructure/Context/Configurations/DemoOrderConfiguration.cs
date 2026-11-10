using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Context.Configurations;

public sealed class DemoOrderConfiguration : IEntityTypeConfiguration<DemoOrder>
{
    public void Configure(EntityTypeBuilder<DemoOrder> builder)
    {
        builder.ToTable("demo_orders", t => { t.HasCheckConstraint("ck_demo_number", "number > 0"); t.HasCheckConstraint("ck_demo_status", "status IN ('PREPARING','READY','COLLECTED','CANCELLED')"); }); builder.HasKey(x => new { x.SessionId, x.Id });
        builder.Property(x => x.GuestHash).HasMaxLength(64); builder.Property(x => x.Status).HasMaxLength(16); builder.HasIndex(x => x.GuestHash).IsUnique(); builder.HasIndex(x => new { x.SessionId, x.Number }).IsUnique();
        builder.HasOne<DemoSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
    }
}
