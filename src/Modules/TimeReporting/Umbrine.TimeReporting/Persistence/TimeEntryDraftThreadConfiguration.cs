using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.TimeReporting.Drafting;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class TimeEntryDraftThreadConfiguration
    : IEntityTypeConfiguration<TimeEntryDraftThread>
{
    public void Configure(EntityTypeBuilder<TimeEntryDraftThread> builder)
    {
        builder.ToTable("draft_assistants");
        builder.HasKey(row => new
        {
            row.OrganizationId,
            row.OwnerId,
            row.PersonId,
            row.MonthStart,
        });
        builder.Property(row => row.Version).IsConcurrencyToken();
        // Native MAF history reads polymorphic metadata in its original property order.
        builder
            .Property(row => row.State)
            .HasConversion(
                state => JsonSerializer.Serialize(state, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<TimeEntryDraftState>(
                        json,
                        (JsonSerializerOptions?)null
                    )!
            )
            .HasColumnType("json");
    }
}
