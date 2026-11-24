using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class LeaveReportingEntryConfiguration
    : IEntityTypeConfiguration<LeaveReportingEntry>
{
    public void Configure(EntityTypeBuilder<LeaveReportingEntry> builder)
    {
        builder.ToTable("leave_entries");
        builder.HasKey(entry => new { entry.OrganizationId, entry.Id });
        builder.HasIndex(entry => new
        {
            entry.OrganizationId,
            entry.PersonId,
            entry.StartsOn,
        });
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Version).IsConcurrencyToken();
        builder.Property(entry => entry.RecordedHours).HasPrecision(4, 2);
    }
}
