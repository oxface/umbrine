using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class TimeEntryHistoryConfiguration
    : IEntityTypeConfiguration<TimeEntryHistoryRecord>
{
    public void Configure(EntityTypeBuilder<TimeEntryHistoryRecord> builder)
    {
        builder.ToTable("entry_history");
        builder.HasKey(history => new
        {
            history.OrganizationId,
            history.EntryId,
            history.Position,
        });
        builder.Property(history => history.ReturnReason).HasMaxLength(2000);
        builder.Property(history => history.Clarification).HasMaxLength(2000);
        builder.Property(history => history.WorkNote).HasMaxLength(WorkEntry.MaxWorkNoteLength);
        builder.ComplexProperty(
            history => history.Details,
            WorkEntryDetailsConfiguration.Configure
        );
    }
}
