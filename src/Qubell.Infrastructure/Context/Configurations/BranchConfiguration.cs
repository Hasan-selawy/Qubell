using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches", t =>
            t.HasCheckConstraint("ck_branches_name", "char_length(btrim(name)) between 1 and 120"));
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.ReviewUrl).HasMaxLength(2048);
        builder.Property(b => b.SocialUrl).HasMaxLength(2048);
        builder.Property(b => b.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(b => b.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasAlternateKey(b => new { b.RestaurantId, b.Id }).HasName("uq_branches_restaurant_id_id");
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(b => b.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(b => b.RestaurantId);
    }
}
