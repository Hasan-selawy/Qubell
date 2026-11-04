using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class GuestLinkConfiguration : IEntityTypeConfiguration<GuestLink>
{
    public void Configure(EntityTypeBuilder<GuestLink> builder)
    {
        builder.ToTable("guest_links", t =>
        {
            t.HasCheckConstraint("ck_guest_links_token_hash", "octet_length(token_hash) = 32");
            t.HasCheckConstraint("ck_guest_links_expiry", "expires_at > created_at");
        });
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(g => g.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(g => g.TokenHash).IsUnique();
        builder.HasIndex(g => g.OrderId);
        builder.HasOne(g => g.Order).WithMany().HasForeignKey(g => g.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}
