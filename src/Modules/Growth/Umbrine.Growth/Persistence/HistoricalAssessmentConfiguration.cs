using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.AssessmentHistory;

namespace Umbrine.Growth.Persistence;

internal sealed class HistoricalAssessmentConfiguration
    : IEntityTypeConfiguration<HistoricalAssessment>
{
    public void Configure(EntityTypeBuilder<HistoricalAssessment> builder)
    {
        builder.ToTable("historical_assessments");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.PersonId,
                x.SourceSha256,
            })
            .IsUnique()
            .HasFilter("\"SourceSha256\" <> ''");
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.PersonName).HasMaxLength(200);
        builder.Property(x => x.CurrentPosition).HasMaxLength(200);
        builder.Property(x => x.TargetPosition).HasMaxLength(200);
        builder.Property(x => x.Context).HasMaxLength(16000);
        builder.Property(x => x.SourceName).HasMaxLength(300);
        builder.Property(x => x.SourceReference).HasMaxLength(2000);
        builder.Property(x => x.SourceSha256).HasMaxLength(64);
        builder.Property(x => x.SourceText).HasMaxLength(1000000);
        builder.Property(x => x.Notes).HasMaxLength(16000);
        builder
            .HasMany(x => x.Participants)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.AssessmentId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Participants)
            .HasField("participants")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.Skills)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.AssessmentId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Skills)
            .HasField("skills")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.Conclusions)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.AssessmentId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Conclusions)
            .HasField("conclusions")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.ReportedSummaries)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.AssessmentId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.ReportedSummaries)
            .HasField("reportedSummaries")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class HistoricalParticipantRowConfiguration
    : IEntityTypeConfiguration<HistoricalParticipantRow>
{
    public void Configure(EntityTypeBuilder<HistoricalParticipantRow> builder)
    {
        builder.ToTable("assessment_participants");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.AssessmentId,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Role).HasMaxLength(200);
    }
}

internal sealed class HistoricalSkillRowConfiguration : IEntityTypeConfiguration<HistoricalSkillRow>
{
    public void Configure(EntityTypeBuilder<HistoricalSkillRow> builder)
    {
        builder.ToTable("assessment_skills");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.AssessmentId,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.SourceLocation).HasMaxLength(300);
        builder.Property(x => x.Category).HasMaxLength(200);
        builder.Property(x => x.SkillName).HasMaxLength(200);
        builder.Property(x => x.RequiredLevel).HasMaxLength(100);
        builder.Property(x => x.AssessedLevel).HasMaxLength(100);
        builder.Property(x => x.RubricReference).HasMaxLength(2000);
        builder.Property(x => x.Narrative).HasMaxLength(64000);
        builder.Property(x => x.PreviousFindings).HasMaxLength(64000);
        builder.Property(x => x.NewEvidence).HasMaxLength(64000);
        builder.Property(x => x.RemainingGaps).HasMaxLength(16000);
        builder.PrimitiveCollection(x => x.LevelOrder).HasColumnType("text[]");
        builder
            .HasMany(x => x.Contributions)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.AssessmentId,
                x.SkillKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Contributions)
            .HasField("contributions")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.Experience)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.AssessmentId,
                x.SkillKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Experience)
            .HasField("experience")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class HistoricalConclusionRowConfiguration
    : IEntityTypeConfiguration<HistoricalConclusionRow>
{
    public void Configure(EntityTypeBuilder<HistoricalConclusionRow> builder)
    {
        builder.ToTable("assessment_conclusions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.AssessmentId,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.ParticipantKey).HasMaxLength(100);
        builder.Property(x => x.Section).HasMaxLength(200);
        builder.Property(x => x.Text).HasMaxLength(64000);
        builder.Property(x => x.SourceLocation).HasMaxLength(300);
    }
}

internal sealed class HistoricalReportedSummaryRowConfiguration
    : IEntityTypeConfiguration<HistoricalReportedSummaryRow>
{
    public void Configure(EntityTypeBuilder<HistoricalReportedSummaryRow> builder)
    {
        builder.ToTable("assessment_reported_summaries");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.AssessmentId,
            x.Position,
        });
        builder.Property(x => x.Category).HasMaxLength(200);
    }
}

internal sealed class HistoricalSkillContributionRowConfiguration
    : IEntityTypeConfiguration<HistoricalSkillContributionRow>
{
    public void Configure(EntityTypeBuilder<HistoricalSkillContributionRow> builder)
    {
        builder.ToTable("assessment_skill_contributions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.AssessmentId,
            x.SkillKey,
            x.ParticipantKey,
        });
        builder.Property(x => x.SkillKey).HasMaxLength(100);
        builder.Property(x => x.ParticipantKey).HasMaxLength(100);
        builder.Property(x => x.AssessedLevel).HasMaxLength(100);
        builder.Property(x => x.Narrative).HasMaxLength(64000);
    }
}

internal sealed class HistoricalExperienceRowConfiguration
    : IEntityTypeConfiguration<HistoricalExperienceRow>
{
    public void Configure(EntityTypeBuilder<HistoricalExperienceRow> builder)
    {
        builder.ToTable("assessment_experience_claims");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.AssessmentId,
            x.SkillKey,
            x.Key,
        });
        builder.Property(x => x.SkillKey).HasMaxLength(100);
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Scope).HasMaxLength(16000);
        builder.Property(x => x.Evidence).HasMaxLength(64000);
        builder.Property(x => x.SourceLocation).HasMaxLength(300);
        builder.Property(x => x.Xp).HasPrecision(18, 4);
    }
}
