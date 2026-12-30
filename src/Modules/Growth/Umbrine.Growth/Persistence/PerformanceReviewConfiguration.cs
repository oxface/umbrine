using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;
using Umbrine.Growth.PerformanceReviews.Assistance;

namespace Umbrine.Growth.Persistence;

internal sealed class PerformanceReviewConfiguration
    : IEntityTypeConfiguration<PerformanceReview>,
        IEntityTypeConfiguration<ReviewStageRow>,
        IEntityTypeConfiguration<ReviewScopeRow>,
        IEntityTypeConfiguration<ReviewParticipantRow>,
        IEntityTypeConfiguration<ReviewDraftFindingRow>,
        IEntityTypeConfiguration<ReviewConsolidatedFindingRow>,
        IEntityTypeConfiguration<ReviewSubmissionRow>,
        IEntityTypeConfiguration<ReviewEventRow>,
        IEntityTypeConfiguration<ReviewSourceRow>,
        IEntityTypeConfiguration<ReviewDraftConversationRow>,
        IEntityTypeConfiguration<ReviewLevelOutcomeRow>,
        IEntityTypeConfiguration<ReviewCoverageReportRow>
{
    public void Configure(EntityTypeBuilder<PerformanceReview> b)
    {
        b.ToTable("performance_reviews");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.PrimitiveCollection(x => x.MeetingAttendeeUserIds).HasColumnType("uuid[]");
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Title).HasMaxLength(300);
        b.Property(x => x.Reason).HasMaxLength(8000);
        b.Property(x => x.PersonName).HasMaxLength(500);
        b.Property(x => x.PersonSlug).HasMaxLength(100);
        b.Property(x => x.ExperiencePolicy).HasColumnType("jsonb");
        b.Property(x => x.CurrentProfile).HasColumnType("jsonb");
        b.Property(x => x.TargetProfile).HasColumnType("jsonb");
        b.Property(x => x.OverallConclusion).HasMaxLength(16000);
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.State,
        });
        b.HasMany(x => x.Stages).WithOne().HasForeignKey(x => new { x.OrganizationId, x.ReviewId });
        b.HasMany(x => x.Skills).WithOne().HasForeignKey(x => new { x.OrganizationId, x.ReviewId });
        b.HasMany(x => x.Participants)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ReviewId });
        b.HasMany(x => x.Findings)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ReviewId });
        b.Navigation(x => x.Stages).AutoInclude();
        b.Navigation(x => x.Skills).AutoInclude();
        b.Navigation(x => x.Participants).AutoInclude();
        b.Navigation(x => x.Findings).AutoInclude();
    }

    public void Configure(EntityTypeBuilder<ReviewStageRow> b)
    {
        b.ToTable("review_stages");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.Key,
        });
        b.Property(x => x.Key).HasMaxLength(100);
        b.Property(x => x.Name).HasMaxLength(300);
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.Position,
        });
    }

    public void Configure(EntityTypeBuilder<ReviewScopeRow> b)
    {
        b.ToTable("review_scope");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.SkillSlug,
        });
        b.Property(x => x.SkillSlug).HasMaxLength(100);
        b.Property(x => x.Name).HasMaxLength(300);
        b.Property(x => x.TargetLevelKey).HasMaxLength(100);
        b.Property(x => x.Definition).HasColumnType("jsonb");
        b.Property(x => x.Classification).HasColumnType("jsonb");
    }

    public void Configure(EntityTypeBuilder<ReviewParticipantRow> b)
    {
        b.ToTable("review_participants");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.Property(x => x.Name).HasMaxLength(500);
        b.Property(x => x.OverallConclusion).HasMaxLength(16000);
        b.HasOne<ReviewStageRow>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ReviewId,
                Key = x.StageKey,
            });
        b.HasMany(x => x.Findings)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ParticipantId });
        b.Navigation(x => x.Findings).AutoInclude();
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.UserId,
        });
    }

    private static void Finding<T>(EntityTypeBuilder<T> b)
        where T : ReviewFindingRow
    {
        b.HasBaseType((Type?)null);
        b.Property(x => x.SkillSlug).HasMaxLength(100);
        b.Property(x => x.LevelKey).HasMaxLength(100);
        b.Property(x => x.Narrative).HasMaxLength(16000);
        b.Property(x => x.ExperienceConfirmation).HasColumnType("jsonb");
        b.Property(x => x.DeferralReason).HasMaxLength(8000);
        b.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.LevelDecision).HasConversion<string>().HasMaxLength(32);
    }

    public void Configure(EntityTypeBuilder<ReviewDraftFindingRow> b)
    {
        Finding(b);
        b.ToTable("review_draft_findings");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.ParticipantId,
            x.SkillSlug,
        });
    }

    public void Configure(EntityTypeBuilder<ReviewConsolidatedFindingRow> b)
    {
        Finding(b);
        b.ToTable("review_consolidated_findings");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.SkillSlug,
        });
    }

    public void Configure(EntityTypeBuilder<ReviewSubmissionRow> b)
    {
        b.ToTable("review_submissions");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Content).HasColumnType("jsonb");
        b.Property(x => x.Scope).HasColumnType("jsonb");
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ReviewParticipantRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ParticipantId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ReviewEventRow> b)
    {
        b.ToTable("review_events");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ActorName).HasMaxLength(500);
        b.Property(x => x.Action).HasMaxLength(100);
        b.Property(x => x.Reason).HasMaxLength(8000);
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ReviewLevelOutcomeRow> b)
    {
        b.ToTable("review_level_outcomes");
        b.HasKey(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.SkillSlug,
        });
        b.Property(x => x.SkillSlug).HasMaxLength(100);
        b.Property(x => x.SkillName).HasMaxLength(300);
        b.Property(x => x.LevelKey).HasMaxLength(100);
        b.Property(x => x.LevelLabel).HasMaxLength(300);
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.ConfirmedAt,
        });
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ReviewSourceRow> b)
    {
        b.ToTable("review_sources");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Content).HasColumnType("jsonb");
        b.HasIndex(x => new
            {
                x.OrganizationId,
                x.ReviewId,
                x.OriginKey,
            })
            .IsUnique();
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ReviewDraftConversationRow> b)
    {
        b.ToTable("review_draft_conversations");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Status).HasMaxLength(32);
        b.Property(x => x.SourceKey).HasMaxLength(64);
        b.Property(x => x.Proposal).HasColumnType("jsonb");
        b.Property(x => x.CoverageSource).HasColumnType("jsonb");
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.ReviewId,
            x.OwnerId,
            x.Kind,
            x.UpdatedAt,
        });
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ReviewCoverageReportRow> b)
    {
        b.ToTable("review_coverage_reports");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Content).HasColumnType("jsonb");
        b.Property(x => x.SourceKey).HasMaxLength(64);
        b.HasIndex(x => new { x.OrganizationId, x.ReviewId });
        b.HasOne<PerformanceReview>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ReviewId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
