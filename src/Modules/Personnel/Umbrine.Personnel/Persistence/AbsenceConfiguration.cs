using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Absence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal sealed class AbsenceConfiguration : IEntityTypeConfiguration<AbsenceRecord>
{
    public void Configure(EntityTypeBuilder<AbsenceRecord> builder)
    {
        builder.ToTable("absences");
        builder.HasKey(row => new { row.OrganizationId, row.Id });
        builder.Property(row => row.Id).ValueGeneratedNever();
        builder
            .HasOne<PersonRow>()
            .WithMany()
            .HasForeignKey(row => new { row.OrganizationId, row.PersonId });
        builder.ComplexProperty(
            row => row.Period,
            period =>
            {
                period.Property(value => value.StartOn).HasColumnName("StartOn");
                period.Property(value => value.EndOn).HasColumnName("EndOn");
                period.Property(value => value.Hours).HasColumnName("Hours").HasPrecision(4, 2);
            }
        );
        builder.Property<Guid[]>("ApproverUserIds").HasColumnType("uuid[]");
        builder.Property<Guid[]>("ApprovedUserIds").HasColumnType("uuid[]");
        builder
            .Property<LeaveApprovalDecision[]>("ApprovalDecisions")
            .HasConversion(
                decisions => JsonSerializer.Serialize(decisions, (JsonSerializerOptions?)null),
                json =>
                    JsonSerializer.Deserialize<LeaveApprovalDecision[]>(
                        json,
                        (JsonSerializerOptions?)null
                    )!,
                new ValueComparer<LeaveApprovalDecision[]>(
                    (first, second) => first!.SequenceEqual(second!),
                    decisions =>
                        decisions.Aggregate(
                            0,
                            (hash, decision) => HashCode.Combine(hash, decision)
                        ),
                    decisions => decisions.ToArray()
                )
            )
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'[]'::jsonb");
        builder.Property(row => row.Description).HasMaxLength(AbsenceRecord.MaxDescriptionLength);
        builder.Property(row => row.CoverageAssignment).HasDefaultValue(1L);
        builder.Property(row => row.Version).IsConcurrencyToken();
    }
}
