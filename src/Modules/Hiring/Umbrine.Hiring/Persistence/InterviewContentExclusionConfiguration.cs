using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewContentExclusionConfiguration
    : IEntityTypeConfiguration<InterviewContentExclusionRow>
{
    public void Configure(EntityTypeBuilder<InterviewContentExclusionRow> builder)
    {
        builder.ToTable("interview_content_exclusions");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.CreatedAt,
        });
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.ItemId,
        });
        builder.Property(x => x.Reason).HasMaxLength(8000);
        builder.ComplexProperty(x => x.Text, InterviewContentTextMapping.Configure);
        builder
            .HasMany(x => x.Criteria)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ExclusionId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Criteria)
            .HasField("criteria")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class ExcludedContentCriterionConfiguration
    : IEntityTypeConfiguration<ExcludedContentCriterion>
{
    public void Configure(EntityTypeBuilder<ExcludedContentCriterion> builder)
    {
        builder.ToTable("interview_content_exclusion_criteria");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ExclusionId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder
            .HasMany(x => x.LevelGuidance)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ExclusionId,
                x.CriterionSlug,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.LevelGuidance)
            .HasField("guidance")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class ExcludedContentGuidanceConfiguration
    : IEntityTypeConfiguration<ExcludedContentGuidance>
{
    public void Configure(EntityTypeBuilder<ExcludedContentGuidance> builder)
    {
        builder.ToTable("interview_content_exclusion_guidance");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ExclusionId,
            x.CriterionSlug,
            x.LevelKey,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.LevelKey).HasMaxLength(100);
    }
}
