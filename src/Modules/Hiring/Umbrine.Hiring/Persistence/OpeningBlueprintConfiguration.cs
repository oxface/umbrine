using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Blueprints;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningBlueprintConfiguration : IEntityTypeConfiguration<OpeningBlueprint>
{
    public void Configure(EntityTypeBuilder<OpeningBlueprint> builder)
    {
        builder.ToTable("opening_blueprints");
        builder.HasKey(x => new { x.OrganizationId, x.OpeningId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Context).HasMaxLength(128000);
        builder.Property(x => x.SourceVersion).HasMaxLength(64);
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder
            .HasMany(x => x.Sections)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Sections)
            .HasField("sections")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BlueprintSectionConfiguration : IEntityTypeConfiguration<BlueprintSection>
{
    public void Configure(EntityTypeBuilder<BlueprintSection> builder)
    {
        builder.ToTable("opening_blueprint_sections");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.OpeningId,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Objective).HasMaxLength(8000);
        builder.Property(x => x.Responsibility).HasMaxLength(200);
        builder
            .HasMany(x => x.Criteria)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.OpeningId,
                x.SectionKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Criteria)
            .HasField("criteria")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class BlueprintSectionCriterionConfiguration
    : IEntityTypeConfiguration<BlueprintSectionCriterion>
{
    public void Configure(EntityTypeBuilder<BlueprintSectionCriterion> builder)
    {
        builder.ToTable("opening_blueprint_section_criteria");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.OpeningId,
            x.SectionKey,
            x.CriterionSlug,
        });
        builder.Property(x => x.SectionKey).HasMaxLength(100);
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
    }
}
