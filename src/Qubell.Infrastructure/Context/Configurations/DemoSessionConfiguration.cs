using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Qubell.Infrastructure.Models;
namespace Qubell.Infrastructure.Context.Configurations;

public sealed class DemoSessionConfiguration : IEntityTypeConfiguration<DemoSession>
{
    public void Configure(EntityTypeBuilder<DemoSession> builder)
    {
        builder.ToTable("demo_sessions"); builder.HasKey(x => x.Id); builder.Property(x => x.CounterHash).HasMaxLength(64); builder.HasIndex(x => x.CounterHash).IsUnique(); builder.HasIndex(x => x.ExpiresAt);
    }
}
