using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntryRecord>
{
    public void Configure(EntityTypeBuilder<TimeEntryRecord> builder)
    {
        builder.ToTable(
            "entries",
            table => table.HasCheckConstraint("ck_entries_positive_hours", "\"Hours\" > 0")
        );
        builder.HasKey(entry => new { entry.OrganizationId, entry.Id });
        builder.HasIndex(entry => new
        {
            entry.OrganizationId,
            entry.PersonId,
            entry.MonthStart,
        });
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
