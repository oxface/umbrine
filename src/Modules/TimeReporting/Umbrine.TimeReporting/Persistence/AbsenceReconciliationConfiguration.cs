using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class AbsenceReconciliationConfiguration
    : IEntityTypeConfiguration<AbsenceReconciliation>
{
    public void Configure(EntityTypeBuilder<AbsenceReconciliation> builder)
    {
        builder.ToTable("absence_reconciliations");
        builder.HasKey(proposal => new { proposal.OrganizationId, proposal.Id });
        builder
            .HasIndex(proposal => new
            {
                proposal.OrganizationId,
                proposal.PersonId,
                proposal.AbsenceId,
                proposal.OriginalMonth,
                proposal.SourceVersion,
            })
            .IsUnique();
        builder.HasIndex(proposal => new
        {
            proposal.OrganizationId,
            proposal.ReportingMonth,
            proposal.Status,
        });
        builder.Property(proposal => proposal.Version).IsConcurrencyToken();
        ConfigureDays(builder.Property(proposal => proposal.Before));
        ConfigureDays(builder.Property(proposal => proposal.After));
    }

    private static void ConfigureDays(PropertyBuilder<ReconciledAbsenceDay[]> days)
    {
        days.HasConversion(
                rows => JsonSerializer.Serialize(rows, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<ReconciledAbsenceDay[]>(
                        json,
                        (JsonSerializerOptions?)null
                    )!,
                new ValueComparer<ReconciledAbsenceDay[]>(
                    (first, second) => first!.SequenceEqual(second!),
                    rows => rows.Aggregate(0, (hash, row) => HashCode.Combine(hash, row)),
                    rows => rows.ToArray()
                )
            )
            .HasColumnType("jsonb");
    }
}
