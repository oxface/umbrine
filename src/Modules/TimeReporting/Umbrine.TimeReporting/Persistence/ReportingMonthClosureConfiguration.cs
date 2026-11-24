using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class ReportingMonthClosureConfiguration
    : IEntityTypeConfiguration<ReportingMonthClosure>
{
    public void Configure(EntityTypeBuilder<ReportingMonthClosure> builder)
    {
        builder.ToTable("month_closures");
        builder.HasKey(closure => new
        {
            closure.OrganizationId,
            closure.PersonId,
            closure.MonthStart,
        });
        builder
            .Property(closure => closure.AbsenceBasis)
            .HasConversion(
                basis => JsonSerializer.Serialize(basis, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<ClosedAbsenceBasis>(
                        json,
                        (JsonSerializerOptions?)null
                    )
            )
            .HasColumnType("jsonb");
        builder
            .Property(closure => closure.Absences)
            .HasConversion(
                entries => JsonSerializer.Serialize(entries, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<ClosedAbsenceReport[]>(
                        json,
                        (JsonSerializerOptions?)null
                    )!,
                new ValueComparer<ClosedAbsenceReport[]>(
                    (first, second) => first!.SequenceEqual(second!),
                    entries => entries.Aggregate(0, (hash, entry) => HashCode.Combine(hash, entry)),
                    entries => entries.ToArray()
                )
            )
            .HasColumnType("jsonb");
    }
}
