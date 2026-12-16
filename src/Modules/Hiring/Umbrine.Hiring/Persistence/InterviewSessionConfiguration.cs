using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Interviews;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewSessionConfiguration : IEntityTypeConfiguration<InterviewSession>
{
    public void Configure(EntityTypeBuilder<InterviewSession> builder)
    {
        builder.ToTable("interview_sessions");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.StartedAt,
        });
        builder.Property(x => x.Slug).HasMaxLength(100);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.ClockStatus).HasDefaultValue(InterviewClockStatus.NotStarted);
        builder.Property(x => x.CandidateName).HasMaxLength(200);
        builder.Property(x => x.OpeningDescription).HasMaxLength(128000);
        builder.Property(x => x.OpeningName).HasMaxLength(200);
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.SharedContext).HasMaxLength(128000);
        builder.Property(x => x.SourceVersion).HasMaxLength(64);
        builder
            .HasMany(x => x.TimeSlices)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.TimeSlices)
            .HasField("timeSlices")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasOne<Consideration>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Sections)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Sections)
            .HasField("sections")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.Criteria)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Criteria)
            .HasField("criteria")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
        builder
            .HasMany(x => x.Participants)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Participants)
            .HasField("participants")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class SessionSectionConfiguration : IEntityTypeConfiguration<SessionSection>
{
    public void Configure(EntityTypeBuilder<SessionSection> builder)
    {
        builder.ToTable("interview_session_sections");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SessionId,
            x.Key,
        });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Objective).HasMaxLength(8000);
        builder.Property(x => x.Responsibility).HasMaxLength(200);
        builder.Property(x => x.DeliveryNotes).HasMaxLength(8000);
        builder.Ignore(x => x.CriterionSlugs);
        builder.PrimitiveCollection<string[]>("criterionSlugs").HasColumnName("CriterionSlugs");
        builder.Ignore(x => x.ParticipantIds);
        builder.PrimitiveCollection<Guid[]>("participantIds").HasColumnName("ParticipantIds");
        builder
            .HasMany(x => x.Materials)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.SessionId,
                x.SectionKey,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Materials)
            .HasField("materials")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class SessionMaterialConfiguration : IEntityTypeConfiguration<SessionMaterial>
{
    public void Configure(EntityTypeBuilder<SessionMaterial> builder)
    {
        builder.ToTable("interview_session_materials");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SessionId,
            x.SectionKey,
            x.Slug,
        });
        builder.Property(x => x.SectionKey).HasMaxLength(100);
        builder.Property(x => x.Slug).HasMaxLength(100);
        builder.Property(x => x.Rationale).HasMaxLength(4000);
        builder.Property(x => x.DiscussionGuide).HasMaxLength(8000);
        builder
            .HasOne<InterviewContentRevisionRow>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.ItemId,
                x.Revision,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SessionParticipantConfiguration : IEntityTypeConfiguration<SessionParticipant>
{
    public void Configure(EntityTypeBuilder<SessionParticipant> builder)
    {
        builder.ToTable("interview_session_participants");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SessionId,
            x.PersonId,
        });
        builder.Property(x => x.DisplayName).HasMaxLength(200);
        builder.HasIndex(x => new { x.OrganizationId, x.SharedUserId });
    }
}

internal sealed class SessionCriterionConfiguration : IEntityTypeConfiguration<SessionCriterion>
{
    public void Configure(EntityTypeBuilder<SessionCriterion> builder)
    {
        // An unresolved Opening target is never also the comparable target.
        builder.ToTable("interview_session_criteria", table =>
            table.HasCheckConstraint(
                "ck_interview_session_criteria_target",
                """("TargetLevelKey" IS NULL OR "UnresolvedTargetLevelKey" IS NULL)"""
            )
        );
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SessionId,
            x.Slug,
        });
        builder.Property(x => x.Slug).HasMaxLength(100);
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(8000);
        builder.Property(x => x.TargetLevelKey).HasMaxLength(100);
        builder.Property(x => x.UnresolvedTargetLevelKey).HasMaxLength(100);
        builder.Property(x => x.AssessmentNotes).HasMaxLength(8000);
        builder
            .HasMany(x => x.Levels)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.SessionId,
                x.CriterionSlug,
            })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Levels)
            .HasField("levels")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class SessionRubricLevelConfiguration : IEntityTypeConfiguration<SessionRubricLevel>
{
    public void Configure(EntityTypeBuilder<SessionRubricLevel> builder)
    {
        builder.ToTable("interview_session_rubric_levels");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.SessionId,
            x.CriterionSlug,
            x.Key,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Label).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(8000);
    }
}

internal sealed class InterviewNotesConfiguration : IEntityTypeConfiguration<InterviewNotesRecord>
{
    public void Configure(EntityTypeBuilder<InterviewNotesRecord> builder)
    {
        builder.ToTable("interview_notes");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder
            .HasIndex(x => new
            {
                x.OrganizationId,
                x.SessionId,
                x.OwnerId,
            })
            .IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.GeneralNotes).HasMaxLength(128000);
        builder
            .HasOne<InterviewSession>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Evidence)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.NotesId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Evidence)
            .HasField("evidence")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class InterviewEvidenceConfiguration
    : IEntityTypeConfiguration<InterviewEvidenceRow>
{
    public void Configure(EntityTypeBuilder<InterviewEvidenceRow> builder)
    {
        builder.ToTable("interview_evidence");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.NotesId,
            x.Id,
        });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.SectionKey).HasMaxLength(100);
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.MaterialSlug).HasMaxLength(100);
        builder.Property(x => x.Text).HasMaxLength(32000);
    }
}
