using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal static class WorkEntryDetailsConfiguration
{
    internal static void Configure(ComplexPropertyBuilder<WorkEntryDetails> details)
    {
        details.Property(value => value.WorkDate).HasColumnName("WorkDate");
        details.Property(value => value.Hours).HasColumnName("Hours");
        details.Property(value => value.OriginalEntryId).HasColumnName("OriginalEntryId");
        details
            .Property(value => value.CorrectionReason)
            .HasColumnName("CorrectionReason")
            .HasMaxLength(2000);
        details.Property(value => value.IsProvisional).HasColumnName("IsProvisional");
        details.ComplexProperty(
            value => value.Attribution,
            attribution =>
            {
                attribution.Property(value => value.ProjectId).HasColumnName("ProjectId");
                attribution
                    .Property(value => value.ProjectName)
                    .HasColumnName("ProjectName")
                    .HasMaxLength(200);
                attribution.Property(value => value.ArticleId).HasColumnName("ArticleId");
                attribution
                    .Property(value => value.ArticleName)
                    .HasColumnName("ArticleName")
                    .HasMaxLength(200);
            }
        );
    }
}
