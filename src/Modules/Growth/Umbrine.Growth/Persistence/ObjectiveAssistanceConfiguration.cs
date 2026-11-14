using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Persistence;

internal sealed class ObjectiveAssistanceConversationConfiguration
    : IEntityTypeConfiguration<ObjectiveAssistanceConversationRow>
{
    public void Configure(EntityTypeBuilder<ObjectiveAssistanceConversationRow> builder)
    {
        builder.ToTable("objective_assistance_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.SourceKey).HasMaxLength(64);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ObjectiveId,
            x.OwnerId,
            x.OwnerPersonId,
            x.Kind,
            x.UpdatedAt,
        });
        builder.ComplexProperty(
            x => x.Proposal,
            proposal =>
            {
                proposal.ToJson().IsRequired(false);
                proposal.ComplexProperty(
                    x => x.Objective,
                    objective =>
                    {
                        objective.IsRequired(false);
                        objective.ComplexCollection(x => x.Requirements);
                    }
                );
                proposal.ComplexCollection(
                    x => x.Coverage,
                    coverage => coverage.Property(x => x.Outcome).HasConversion<string>()
                );
            }
        );
        builder.ComplexCollection(
            x => x.Requirements,
            requirements =>
            {
                requirements.ToJson();
                requirements.ComplexProperty(x => x.Reference).IsRequired(false);
            }
        );
        builder
            .HasOne<RoadmapObjective>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ObjectiveId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ObjectiveAssistanceResultConfiguration
    : IEntityTypeConfiguration<ObjectiveAssistanceResultRow>
{
    public void Configure(EntityTypeBuilder<ObjectiveAssistanceResultRow> builder)
    {
        builder.ToTable("objective_assistance_results");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.SourceKey).HasMaxLength(64);
        builder.Property(x => x.Content).HasColumnType("jsonb");
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ObjectiveId,
            x.AppliedAt,
        });
        builder
            .HasOne<RoadmapObjective>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, Id = x.ObjectiveId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
