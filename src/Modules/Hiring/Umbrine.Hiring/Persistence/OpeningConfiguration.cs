using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningConfiguration : IEntityTypeConfiguration<Opening>
{
    public void Configure(EntityTypeBuilder<Opening> builder)
    {
        builder.ToTable("openings");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Code).HasMaxLength(100);
        builder.Property(x => x.CodeSlug).HasMaxLength(100).UseCollation("C");
        builder
            .HasMany(x => x.Addresses)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .Navigation(x => x.Addresses)
            .HasField("addresses")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.Property(x => x.Description).HasMaxLength(8000);
        builder.Property(x => x.BackgroundNotes).HasMaxLength(16000);
        builder.ComplexProperty(
            x => x.OpeningType,
            selection =>
            {
                selection.IsRequired(false);
                selection.Property(x => x.Slug).HasColumnName("OpeningTypeSlug").HasMaxLength(100);
                selection.Property(x => x.Revision).HasColumnName("OpeningTypeRevision");
            }
        );
        builder
            .HasMany(x => x.AdditionalCriteria)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasMany(x => x.Requirements)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.AdditionalCriteria)
            .HasField("additionalCriteria")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .Navigation(x => x.Requirements)
            .HasField("requirements")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class OpeningRequirementConfiguration : IEntityTypeConfiguration<OpeningRequirement>
{
    public void Configure(EntityTypeBuilder<OpeningRequirement> builder)
    {
        builder.ToTable("opening_requirements");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.OpeningId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.TargetLevelKey).HasMaxLength(100);
        builder.Property(x => x.Priority).HasConversion<string>();
        builder.Property(x => x.AssessmentNotes).HasMaxLength(8000);
    }
}

internal sealed class OpeningAdditionalCriterionConfiguration
    : IEntityTypeConfiguration<OpeningAdditionalCriterion>
{
    public void Configure(EntityTypeBuilder<OpeningAdditionalCriterion> builder)
    {
        builder.ToTable("opening_additional_criteria");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.OpeningId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
    }
}

internal sealed class OpeningAddressConfiguration : IEntityTypeConfiguration<OpeningAddress>
{
    public void Configure(EntityTypeBuilder<OpeningAddress> builder)
    {
        builder.ToTable("opening_addresses");
        builder.HasKey(x => new { x.OrganizationId, x.Slug });
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
    }
}
