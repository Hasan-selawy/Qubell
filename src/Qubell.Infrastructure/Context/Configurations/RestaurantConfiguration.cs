using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
using Qubell.Infrastructure.Models.Enums;
using Qubell.Shared.Utilities;

namespace Qubell.Infrastructure.Context.Configurations;

internal sealed class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> builder)
    {
        builder.ToTable("restaurants", t =>
        {
            t.HasCheckConstraint("ck_restaurants_name", "char_length(btrim(name)) between 1 and 120");
            t.HasCheckConstraint("ck_restaurants_slug", $"slug ~ '{SlugRules.Pattern}'");
            t.HasCheckConstraint("ck_restaurants_slug_lower", "slug = lower(slug)");
            t.HasCheckConstraint(
                "ck_restaurants_primary_color",
                "primary_color is null or primary_color ~ '^#[0-9a-f]{6}$'");
            t.HasCheckConstraint(
                "ck_restaurants_secondary_color",
                "secondary_color is null or secondary_color ~ '^#[0-9a-f]{6}$'");
            t.HasCheckConstraint(
                "ck_restaurants_default_language",
                "default_language in ('ar', 'en')");
            t.HasCheckConstraint(
                "ck_restaurants_order_numbering_mode",
                "order_numbering_mode in ('AUTO', 'MANUAL')");
            t.HasCheckConstraint(
                "ck_restaurants_kitchen_scene",
                "kitchen_scene in ('GRILL', 'COFFEE', 'BAKERY', 'JUICE')");
        });
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Slug).HasMaxLength(40);
        builder.Property(r => r.TimeZone).IsRequired().HasDefaultValue("UTC");
        builder.Property(r => r.DefaultLanguage).HasDefaultValue(Language.Ar);
        builder.Property(r => r.OrderNumberingMode).HasDefaultValue(OrderNumberingMode.Auto);
        builder.Property(r => r.KitchenScene).HasDefaultValue(KitchenScene.Grill);
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(r => r.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(r => r.Slug).IsUnique();
    }
}
