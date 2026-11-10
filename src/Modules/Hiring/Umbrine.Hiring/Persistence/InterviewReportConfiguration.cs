using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Interviews.Reports;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewReportConfiguration : IEntityTypeConfiguration<InterviewReport>
{
    public void Configure(EntityTypeBuilder<InterviewReport> builder)
    {
        builder.ToTable("interview_reports");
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
        builder
            .Property(x => x.State)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(InterviewReportState.Draft);
        builder.Property(x => x.Revision).HasDefaultValue(1);
        builder.Property(x => x.Summary).HasMaxLength(16000);
        builder.Property(x => x.ImpressionComment).HasMaxLength(8000);
        builder.Property(x => x.TranscriptText).HasMaxLength(128000);
        builder.Property(x => x.OverallRating).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.SourceVersion).HasMaxLength(64);
        builder.Ignore(x => x.EvidenceIds);
        builder.PrimitiveCollection<Guid[]>("evidenceIds").HasColumnName("EvidenceIds");
        builder
            .HasOne<InterviewSession>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(x => x.Findings)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.ReportId })
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .Navigation(x => x.Findings)
            .HasField("findings")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}

internal sealed class ReportFindingConfiguration : IEntityTypeConfiguration<ReportFinding>
{
    public void Configure(EntityTypeBuilder<ReportFinding> builder)
    {
        builder.ToTable("interview_report_findings");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ReportId,
            x.CriterionSlug,
        });
        builder.Property(x => x.CriterionSlug).HasMaxLength(100);
        builder.Property(x => x.LevelKey).HasMaxLength(100);
        builder.Property(x => x.Evidence).HasMaxLength(16000);
        builder.Property(x => x.Comment).HasMaxLength(16000);
        builder.Property(x => x.RequirementGap).HasMaxLength(8000);
        builder.Ignore(x => x.SourceKeys);
        builder.PrimitiveCollection<string[]>("sourceKeys").HasColumnName("SourceKeys");
    }
}

internal sealed class InterviewReportConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid SessionId { get; init; }
    public Guid OwnerId { get; init; }
    public long Version { get; set; } = 1;
    public long InputVersion { get; set; }
    public string Status { get; set; } = "review";
    public string WorkflowVersion { get; init; } = "";
    public string Model { get; init; } = "";
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? NativeSessionId { get; set; }
    public string? RequestId { get; set; }
    public InterviewReportContent? Proposal { get; set; }
    public string InputSourceVersion { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class InterviewReportConversationConfiguration
    : IEntityTypeConfiguration<InterviewReportConversationRow>
{
    public void Configure(EntityTypeBuilder<InterviewReportConversationRow> builder)
    {
        builder.ToTable("interview_report_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.SessionId,
            x.OwnerId,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Status).HasMaxLength(30);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder.Property(x => x.InputSourceVersion).HasMaxLength(64);
        builder
            .HasOne<InterviewSession>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SessionId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ComplexProperty(
            x => x.Proposal,
            proposal =>
            {
                proposal.ToJson("ProposalJson").IsRequired(false);
                proposal.Ignore(x => x.Findings);
                proposal.ComplexCollection<List<InterviewReportFinding>, InterviewReportFinding>(
                    "findings",
                    findings =>
                    {
                        findings.HasJsonPropertyName(nameof(InterviewReportContent.Findings));
                        findings.Ignore(x => x.SourceKeys);
                        findings
                            .PrimitiveCollection<List<string>>("sourceKeys")
                            .HasJsonPropertyName(nameof(InterviewReportFinding.SourceKeys));
                    }
                );
            }
        );
    }
}
