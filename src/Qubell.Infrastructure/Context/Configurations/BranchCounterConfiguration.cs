using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class BranchCounterConfiguration : IEntityTypeConfiguration<BranchCounter>
{
    public void Configure(EntityTypeBuilder<BranchCounter> builder)
    {
        builder.ToTable("branch_counters", t =>
        {
            t.HasCheckConstraint("ck_branch_counters_last_number", "last_number >= 0");
            t.HasCheckConstraint("ck_branch_counters_queue_revision", "queue_revision >= 0");
            t.HasCheckConstraint("ck_branch_counters_run", "run > 0");
        });
        builder.HasKey(c => c.BranchId);
        builder.Property(c => c.BranchId).ValueGeneratedNever();
        builder.Property(c => c.LastNumber).HasDefaultValue(0);
        builder.Property(c => c.QueueRevision).HasDefaultValue(0L);
        builder.Property(c => c.Run).HasDefaultValue(1L);
        builder.HasOne<Branch>().WithMany().HasForeignKey(c => c.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}
