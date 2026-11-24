using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntryRecord>
{
    public void Configure(EntityTypeBuilder<TimeEntryRecord> builder)
    {
        builder.ToTable(
            "entries",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_entries_hours",
                    """
                    ("OriginalEntryId" IS NULL AND "CorrectionReason" IS NULL AND "Hours" > 0)
                    OR ("OriginalEntryId" IS NOT NULL AND "CorrectionReason" IS NOT NULL
                        AND "Hours" <> 0 AND "WorkDate" < "MonthStart" AND NOT "IsProvisional")
                    """
                );
                table.HasCheckConstraint(
                    "ck_entries_reallocation_reference",
                    """
                    "ReallocationId" IS NULL OR "OriginalEntryId" IS NOT NULL
                    """
                );
            }
        );
        builder.HasKey(entry => new { entry.OrganizationId, entry.Id });
        builder.HasIndex(entry => new
        {
            entry.OrganizationId,
            entry.PersonId,
            entry.MonthStart,
        });
        builder
            .HasIndex(entry => new { entry.OrganizationId, entry.ReallocationId })
            .HasFilter("\"ReallocationId\" IS NOT NULL");
        builder.Property(entry => entry.PersonName).HasMaxLength(200);
        builder.Property(entry => entry.Version).IsConcurrencyToken();
        builder.ComplexProperty(entry => entry.Details, WorkEntryDetailsConfiguration.Configure);
        builder
            .HasMany(entry => entry.History)
            .WithOne()
            .HasForeignKey(history => new { history.OrganizationId, history.EntryId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(entry => entry.History).HasField("_history");
    }
}
