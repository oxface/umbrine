using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring.Persistence;

internal sealed class HiringWorkflowConfiguration : IEntityTypeConfiguration<HiringWorkflowRevision>
{
    public void Configure(EntityTypeBuilder<HiringWorkflowRevision> builder)
    {
        builder.ToTable("workflow_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.TemplateId,
            x.Revision,
        });
        builder.Property(x => x.Name).HasMaxLength(200);
        builder
            .HasMany(x => x.Stages)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.TemplateId,
                x.Revision,
            });
        builder.Navigation(x => x.Stages).AutoInclude();
    }
}

internal sealed class HiringWorkflowStageConfiguration
    : IEntityTypeConfiguration<HiringWorkflowStageRow>
{
    public void Configure(EntityTypeBuilder<HiringWorkflowStageRow> builder)
    {
        builder.ToTable("workflow_stages");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.TemplateId,
            x.Revision,
            x.Position,
        });
        builder.Property(x => x.Position).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(200);
        builder
            .HasMany(x => x.Interviews)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.TemplateId,
                x.Revision,
                x.StagePosition,
            });
        builder.Navigation(x => x.Interviews).AutoInclude();
    }
}

internal sealed class HiringWorkflowInterviewConfiguration
    : IEntityTypeConfiguration<HiringWorkflowInterviewRow>
{
    public void Configure(EntityTypeBuilder<HiringWorkflowInterviewRow> builder)
    {
        builder.ToTable("workflow_interview_activities");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.TemplateId,
            x.Revision,
            x.StagePosition,
            x.Position,
        });
        builder.Property(x => x.Position).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.BlueprintName).HasMaxLength(200);
        builder.Property(x => x.RequiredAssessorCount).HasDefaultValue(1);
        builder.Property(x => x.Description).HasMaxLength(16000);
        builder
            .HasMany(x => x.Sections)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.TemplateId,
                x.Revision,
                x.StagePosition,
                x.InterviewPosition,
            });
        builder.Navigation(x => x.Sections).AutoInclude();
        builder
            .HasMany(x => x.KitQuestions)
            .WithOne()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.TemplateId,
                x.Revision,
                x.StagePosition,
                x.InterviewPosition,
            });
        builder.Navigation(x => x.KitQuestions).AutoInclude();
    }
}

internal sealed class HiringWorkflowSectionConfiguration
    : IEntityTypeConfiguration<HiringWorkflowSectionRow>
{
    public void Configure(EntityTypeBuilder<HiringWorkflowSectionRow> builder)
    {
        builder.ToTable("workflow_interview_sections");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.TemplateId,
            x.Revision,
            x.StagePosition,
            x.InterviewPosition,
            x.Position,
        });
        builder.Property(x => x.Position).ValueGeneratedNever();
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Objective).HasMaxLength(8000);
        builder.Property(x => x.Responsibility).HasMaxLength(200);
    }
}

internal sealed class OpeningHiringWorkflowConfiguration
    : IEntityTypeConfiguration<OpeningHiringWorkflowRow>
{
    public void Configure(EntityTypeBuilder<OpeningHiringWorkflowRow> builder)
    {
        builder.ToTable("opening_workflow_selections");
        builder.HasKey(x => new { x.OrganizationId, x.OpeningId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<HiringWorkflowRevision>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.TemplateId,
                x.Revision,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<HiringWorkflowRevision>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.PlanTemplateId,
                x.Revision,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HiringWorkflowQuestionConfiguration
    : IEntityTypeConfiguration<HiringWorkflowQuestionRow>
{
    public void Configure(EntityTypeBuilder<HiringWorkflowQuestionRow> builder)
    {
        builder.ToTable("workflow_interview_questions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.TemplateId,
            x.Revision,
            x.StagePosition,
            x.InterviewPosition,
            x.Position,
        });
        builder.Property(x => x.Position).ValueGeneratedNever();
        builder.Property(x => x.SectionKey).HasMaxLength(100);
        builder.Property(x => x.Slug).HasMaxLength(200);
        builder.Property(x => x.Name).HasMaxLength(200);
    }
}
