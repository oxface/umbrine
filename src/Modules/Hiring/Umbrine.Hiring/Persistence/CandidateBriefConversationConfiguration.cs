using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;

namespace Umbrine.Hiring.Persistence;

internal sealed class CandidateBriefConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid ConsiderationId { get; init; }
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
    public CandidateBriefContent? Proposal { get; set; }
    public string InputSourceVersion { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class CandidateBriefConversationConfiguration
    : IEntityTypeConfiguration<CandidateBriefConversationRow>
{
    public void Configure(EntityTypeBuilder<CandidateBriefConversationRow> builder)
    {
        builder.ToTable("candidate_brief_conversations");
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
                CandidateBriefJson.Configure(proposal);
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

internal static class CandidateBriefJson
{
    internal static void Configure(ComplexPropertyBuilder<CandidateBriefContent> content)
    {
        content.Ignore(x => x.Findings);
        content.ComplexCollection<List<CandidateBriefFinding>, CandidateBriefFinding>(
            "findings",
            findings =>
            {
                findings.HasJsonPropertyName(nameof(CandidateBriefContent.Findings));
                findings.Ignore(x => x.SourceKeys);
                findings
                    .PrimitiveCollection<List<string>>("sourceKeys")
                    .HasJsonPropertyName(nameof(CandidateBriefFinding.SourceKeys));
                findings.Ignore(x => x.Warnings);
                findings.ComplexCollection<List<CandidateBriefWarning>, CandidateBriefWarning>(
                    "warnings",
                    warnings =>
                    {
                        warnings.HasJsonPropertyName(nameof(CandidateBriefFinding.Warnings));
                        warnings.Property(x => x.Kind).HasConversion<string>();
                        warnings.Ignore(x => x.SourceKeys);
                        warnings
                            .PrimitiveCollection<List<string>>("sourceKeys")
                            .HasJsonPropertyName(nameof(CandidateBriefWarning.SourceKeys));
                    }
                );
            }
        );
    }
}
