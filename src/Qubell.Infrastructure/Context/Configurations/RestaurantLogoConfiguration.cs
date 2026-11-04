using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class RestaurantLogoConfiguration : IEntityTypeConfiguration<RestaurantLogo>
{
    public void Configure(EntityTypeBuilder<RestaurantLogo> builder)
    {
        builder.ToTable("restaurant_logos", t =>
        {
            t.HasCheckConstraint("ck_restaurant_logos_content_size", "octet_length(content) <= 2097152");
            t.HasCheckConstraint("ck_restaurant_logos_width", "width between 1 and 512");
            t.HasCheckConstraint("ck_restaurant_logos_height", "height between 1 and 512");
            t.HasCheckConstraint("ck_restaurant_logos_sha256", "octet_length(sha256) = 32");
        });
        builder.HasKey(l => l.RestaurantId);
        builder.Property(l => l.RestaurantId).ValueGeneratedNever();
        builder.Property(l => l.ContentType).HasMaxLength(100);
        builder.Property(l => l.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(l => l.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasOne<Restaurant>().WithMany().HasForeignKey(l => l.RestaurantId).OnDelete(DeleteBehavior.Cascade);
    }
}
