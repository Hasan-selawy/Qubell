using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class BranchAccountConfiguration : IEntityTypeConfiguration<BranchAccount>
{
    public void Configure(EntityTypeBuilder<BranchAccount> builder)
    {
        builder.ToTable("branch_accounts", t =>
            t.HasCheckConstraint("ck_branch_accounts_login_name", "login_name ~ '^[a-z0-9][a-z0-9-]{2,39}$'"));
        builder.HasKey(a => a.BranchId);
        builder.Property(a => a.BranchId).ValueGeneratedNever();
        builder.Property(a => a.LoginName).HasMaxLength(40);
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(a => a.UpdatedAt).HasDefaultValueSql("now()");
        builder.Property(a => a.PasswordRotatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(a => a.UserId).IsUnique();
        builder.HasIndex(a => a.LoginName).IsUnique();
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(a => new { a.RestaurantId, a.BranchId })
            .HasPrincipalKey(b => new { b.RestaurantId, b.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
