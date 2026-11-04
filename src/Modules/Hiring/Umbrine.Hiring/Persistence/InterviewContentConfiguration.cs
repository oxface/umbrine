using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewContentConfiguration : IEntityTypeConfiguration<InterviewContentItem>
{
    public void Configure(EntityTypeBuilder<InterviewContentItem> builder)
    {
        builder.ToTable("interview_content");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class InterviewContentRevisionConfiguration
    : IEntityTypeConfiguration<InterviewContentRevisionRow>
{
    public void Configure(EntityTypeBuilder<InterviewContentRevisionRow> builder)
    {
        builder.ToTable("interview_content_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ItemId,
            x.Number,
        });
        builder.Property(x => x.Kind).HasConversion<string>();
        builder.ComplexProperty(
            x => x.Text,
            text =>
            {
                InterviewContentTextMapping.Configure(text);
                text.Property(x => x.Name).UseCollation("C");
            }
        );
        builder
            .HasMany(x => x.Criteria)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ItemId,
                x.ContentRevision,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Criteria)
            .HasField("criteria")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder.Property(x => x.Context).HasMaxLength(128000);
        builder
            .HasOne<InterviewContentItem>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ItemId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ContentCriterionConfiguration : IEntityTypeConfiguration<ContentCriterion>
{
    public void Configure(EntityTypeBuilder<ContentCriterion> builder)
    {
        builder.ToTable("interview_content_criteria");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ItemId,
            x.ContentRevision,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder
            .HasMany(x => x.LevelGuidance)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ItemId,
                x.ContentRevision,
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

internal sealed class ContentLevelGuidanceConfiguration
    : IEntityTypeConfiguration<ContentLevelGuidance>
{
    public void Configure(EntityTypeBuilder<ContentLevelGuidance> builder)
    {
        builder.ToTable("interview_content_level_guidance");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ItemId,
            x.ContentRevision,
            x.CriterionSlug,
            x.LevelKey,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.LevelKey).HasMaxLength(100);
    }
}
