using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Context.Configurations;

public sealed class DemoBudgetConfiguration : IEntityTypeConfiguration<DemoBudget>
{
    public void Configure(EntityTypeBuilder<DemoBudget> builder) { builder.ToTable("demo_budgets"); builder.HasKey(x => new { x.Key, x.Window }); builder.Property(x => x.Key).HasMaxLength(160); }
}
