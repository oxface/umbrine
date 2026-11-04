using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewContentBatchRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid OwnerId { get; init; }
    public string CriterionSlug { get; init; } = "";
    public int Revision { get; init; }
    public InterviewContentKind Kind { get; init; }
    public int Count { get; init; }
    public string Notes { get; init; } = "";
    public string? TechnologyContext { get; init; }
    public long Version { get; set; } = 1;
    public string Status { get; set; } = "review";
    public string WorkflowVersion { get; init; } = "";
    public string Model { get; init; } = "";
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public string InputSourceVersion { get; set; } = "";
    public InterviewContentBatchProposal? Proposal { get; set; }
    public List<string> CreatedSlugs { get; set; } = [];
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class InterviewContentBatchConfiguration
    : IEntityTypeConfiguration<InterviewContentBatchRow>
{
    public void Configure(EntityTypeBuilder<InterviewContentBatchRow> builder)
    {
        builder.ToTable("interview_content_batches");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.CriterionSlug,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Kind).HasConversion<string>();
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.Notes).HasMaxLength(128000);
        builder.Property(x => x.InputSourceVersion).HasMaxLength(64);
        builder.ComplexProperty(
            x => x.Proposal,
            proposal =>
            {
                proposal.ToJson("ProposalJson").IsRequired(false);
                proposal.Ignore(x => x.Items);
                proposal.ComplexCollection<
                    List<InterviewContentProposal>,
                    InterviewContentProposal
                >(
                    "items",
                    items =>
                    {
                        items.HasJsonPropertyName(nameof(InterviewContentBatchProposal.Items));
                        items.ComplexProperty(x => x.Text, InterviewContentJson.ConfigureText);
                        items.Ignore(x => x.Criteria);
                        items.ComplexCollection<
                            List<InterviewCriterionReference>,
                            InterviewCriterionReference
                        >("criteria", InterviewContentJson.ConfigureReferences);
                    }
                );
            }
        );
    }
}
