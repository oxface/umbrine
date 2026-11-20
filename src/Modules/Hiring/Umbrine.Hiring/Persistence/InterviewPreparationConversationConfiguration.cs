using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Preparation;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewPreparationConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid ConsiderationId { get; init; }
    public int ActivityKey { get; init; }
    public Guid OwnerId { get; init; }
    public long Version { get; set; } = 1;
    public long InputVersion { get; set; }
    public Guid[] ParticipantIds { get; set; } = [];
    public string Status { get; set; } = "review";
    public string WorkflowVersion { get; init; } = "";
    public string Model { get; init; } = "";
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public InterviewPreparationProposal? Proposal { get; set; }
    public string InputSourceVersion { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class InterviewPreparationConversationConfiguration
    : IEntityTypeConfiguration<InterviewPreparationConversationRow>
{
    public void Configure(EntityTypeBuilder<InterviewPreparationConversationRow> builder)
    {
        builder.ToTable("interview_preparation_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.ConsiderationId,
            x.OwnerId,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.ComplexProperty(
            x => x.Proposal,
            proposal =>
            {
                proposal.ToJson("ProposalJson").IsRequired(false);
                proposal.Ignore(x => x.Sections);
                proposal.ComplexCollection<
                    List<InterviewSectionSelection>,
                    InterviewSectionSelection
                >(
                    "sections",
                    sections =>
                    {
                        sections.HasJsonPropertyName(nameof(InterviewPreparationProposal.Sections));
                        sections.Ignore(x => x.ParticipantIds);
                        sections
                            .PrimitiveCollection<List<Guid>>("participantIds")
                            .HasJsonPropertyName(nameof(InterviewSectionSelection.ParticipantIds));
                        sections.Ignore(x => x.Materials);
                        sections.ComplexCollection<List<PreparedMaterial>, PreparedMaterial>(
                            "materials",
                            materials =>
                                materials.HasJsonPropertyName(
                                    nameof(InterviewSectionSelection.Materials)
                                )
                        );
                    }
                );
            }
        );
        builder.Property(x => x.InputSourceVersion).HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(30);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder
            .HasOne<Consideration>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ConsiderationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
