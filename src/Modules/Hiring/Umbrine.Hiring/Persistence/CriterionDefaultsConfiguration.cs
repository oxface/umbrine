using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Criteria;

namespace Umbrine.Hiring.Persistence;

internal sealed class CriterionDefaultsConfiguration
    : IEntityTypeConfiguration<CriterionDefaultsRow>
{
    public void Configure(EntityTypeBuilder<CriterionDefaultsRow> builder)
    {
        builder.ToTable("criterion_defaults");
        builder.HasKey(x => x.OrganizationId);
        builder
            .HasMany(x => x.Levels)
            .WithOne()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Levels)
            .HasField("levels")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class CriterionDefaultLevelConfiguration
    : IEntityTypeConfiguration<CriterionDefaultLevel>
{
    public void Configure(EntityTypeBuilder<CriterionDefaultLevel> builder)
    {
        builder.ToTable("criterion_default_levels");
        builder.HasKey(x => new { x.OrganizationId, x.Key });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Label).HasMaxLength(100);
    }
}
