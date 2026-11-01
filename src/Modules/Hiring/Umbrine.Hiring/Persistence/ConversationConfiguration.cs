using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria;

namespace Umbrine.Hiring.Persistence;

internal sealed class CriterionConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid CriterionId { get; init; }
    public Guid OwnerId { get; init; }
    public long Version { get; set; } = 1;
    public long InputVersion { get; set; }
    public string Status { get; set; } = "review";
    public string WorkflowVersion { get; init; } = "";
    public string Model { get; init; } = "";
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public CriterionDraft? Proposal { get; set; }
    public CriterionProposalScope Scope { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<CriterionConversationRow>
{
    public void Configure(EntityTypeBuilder<CriterionConversationRow> builder)
    {
        builder.ToTable("criterion_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.CriterionId,
            x.OwnerId,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        HiringConversationJson.ConfigureProposal(builder.ComplexProperty(x => x.Proposal));
        builder.Property(x => x.Status).HasMaxLength(30);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder
            .HasOne<AssessmentCriterion>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.CriterionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
