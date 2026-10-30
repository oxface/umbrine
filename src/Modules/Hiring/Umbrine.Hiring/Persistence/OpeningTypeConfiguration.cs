using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.OpeningTypes;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningTypeConfiguration : IEntityTypeConfiguration<OpeningType>
{
    public void Configure(EntityTypeBuilder<OpeningType> builder)
    {
        builder.ToTable("opening_types");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class OpeningTypeRevisionConfiguration
    : IEntityTypeConfiguration<OpeningTypeRevisionRow>
{
    public void Configure(EntityTypeBuilder<OpeningTypeRevisionRow> builder)
    {
        builder.ToTable("opening_type_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.OpeningTypeId,
            x.Number,
        });
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.Property(x => x.Description).HasMaxLength(8000);
        builder.Property(x => x.BackgroundNotes).HasMaxLength(16000);
        builder
            .HasOne<OpeningType>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningTypeId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Criteria)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.OpeningTypeId,
                x.OpeningTypeRevision,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OpeningTypeCriterionConfiguration
    : IEntityTypeConfiguration<OpeningTypeCriterionRow>
{
    public void Configure(EntityTypeBuilder<OpeningTypeCriterionRow> builder)
    {
        builder.ToTable("opening_type_criteria");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.OpeningTypeId,
            x.OpeningTypeRevision,
            x.CriterionId,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100).UseCollation("C");
        builder
            .HasOne<CriterionRevisionRow>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.CriterionId,
                x.CriterionRevision,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
