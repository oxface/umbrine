using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring.Persistence;

internal sealed class HiringPipelineConfiguration : IEntityTypeConfiguration<HiringPipelineCase>
{
    public void Configure(EntityTypeBuilder<HiringPipelineCase> builder)
    {
        builder.ToTable("pipeline_cases");
        builder.HasKey(x => new { x.OrganizationId, x.ConsiderationId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.ExternalReference).HasMaxLength(500);
        builder
            .HasOne<Consideration>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId })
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
            .HasMany(x => x.Assessments)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId });
        builder.Navigation(x => x.Assessments).AutoInclude();
        builder
            .HasMany(x => x.Decisions)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId });
        builder.Navigation(x => x.Decisions).AutoInclude();
    }
}

internal sealed class HiringPipelineAssessmentConfiguration
    : IEntityTypeConfiguration<HiringPipelineAssessment>
{
    public void Configure(EntityTypeBuilder<HiringPipelineAssessment> builder)
    {
        builder.ToTable("pipeline_assessments");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.StagePosition,
            x.InterviewPosition,
        });
        builder
            .HasOne<InterviewSession>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.OrganizationId, x.SessionId }).IsUnique();
    }
}

internal sealed class HiringPipelineDecisionConfiguration
    : IEntityTypeConfiguration<HiringPipelineDecision>
{
    public void Configure(EntityTypeBuilder<HiringPipelineDecision> builder)
    {
        builder.ToTable("pipeline_decisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.Version,
        });
        builder.Property(x => x.Version).ValueGeneratedNever();
        builder.Property(x => x.Reason).HasMaxLength(4000);
        builder.Property(x => x.HandoffNotes).HasMaxLength(4000);
        builder.Property(x => x.EvidenceVersion).HasMaxLength(64);
    }
}
