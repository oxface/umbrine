using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Interviews.Reports;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewReportFormatDefaultsConfiguration
    : IEntityTypeConfiguration<InterviewReportFormatDefaultsRow>
{
    public void Configure(EntityTypeBuilder<InterviewReportFormatDefaultsRow> builder)
    {
        builder.ToTable("interview_report_format_defaults");
        builder.HasKey(x => x.OrganizationId);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .Property(x => x.OverallSummary)
            .HasMaxLength(InterviewReportFormatDefaultsRow.MaximumLength);
        builder
            .Property(x => x.CriterionFinding)
            .HasMaxLength(InterviewReportFormatDefaultsRow.MaximumLength);
    }
}
