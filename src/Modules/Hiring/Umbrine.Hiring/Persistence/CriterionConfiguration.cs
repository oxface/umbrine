using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Criteria;

namespace Umbrine.Hiring.Persistence;

internal sealed class CriterionConfiguration : IEntityTypeConfiguration<AssessmentCriterion>
{
    public void Configure(EntityTypeBuilder<AssessmentCriterion> builder)
    {
        builder.ToTable("criteria");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class CriterionRevisionConfiguration
    : IEntityTypeConfiguration<CriterionRevisionRow>
{
    public void Configure(EntityTypeBuilder<CriterionRevisionRow> builder)
    {
        builder.ToTable("criterion_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.CriterionId,
            x.Number,
        });
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.Property(x => x.Description).HasMaxLength(8000);
        builder
            .HasMany(x => x.Levels)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.CriterionId,
                x.Revision,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Levels)
            .HasField("levels")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Property(x => x.Context).HasMaxLength(16000);
        builder
            .HasOne<AssessmentCriterion>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CriterionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CriterionRubricLevelConfiguration
    : IEntityTypeConfiguration<CriterionRubricLevel>
{
    public void Configure(EntityTypeBuilder<CriterionRubricLevel> builder)
    {
        builder.ToTable("criterion_rubric_levels");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.CriterionId,
            x.Revision,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Label).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(16000);
    }
}
