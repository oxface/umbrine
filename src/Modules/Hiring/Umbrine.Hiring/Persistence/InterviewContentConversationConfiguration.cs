using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewContentConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid ItemId { get; init; }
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
    public InterviewContentProposal? Proposal { get; set; }
    public string InputSourceVersion { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class InterviewContentConversationConfiguration
    : IEntityTypeConfiguration<InterviewContentConversationRow>
{
    public void Configure(EntityTypeBuilder<InterviewContentConversationRow> builder)
    {
        builder.ToTable("interview_content_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ItemId,
            x.OwnerId,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.ComplexProperty(
            x => x.Proposal,
            proposal =>
            {
                proposal.ToJson("ProposalJson").IsRequired(false);
                InterviewContentJson.ConfigureProposal(proposal);
            }
        );
        builder.Property(x => x.InputSourceVersion).HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(30);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder
            .HasOne<InterviewContentItem>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ItemId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
