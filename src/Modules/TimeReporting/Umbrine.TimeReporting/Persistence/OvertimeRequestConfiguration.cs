using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class OvertimeRequestConfiguration : IEntityTypeConfiguration<OvertimeRequest>
{
    public void Configure(EntityTypeBuilder<OvertimeRequest> builder)
    {
        builder.ToTable("overtime_requests", table =>
        {
            table.HasCheckConstraint("CK_overtime_requests_positive_hours", "\"Hours\" > 0");
            table.HasCheckConstraint(
                "CK_overtime_requests_work_context",
                """
                ("EntryId" IS NULL AND "EntryHours" IS NULL AND "ArticleName" IS NULL
                    AND "AdjustmentMonth" IS NULL AND "AdvanceRequestId" IS NULL)
                OR ("EntryId" IS NOT NULL AND "EntryHours" IS NOT NULL AND "ArticleName" IS NOT NULL)
                """
            );
            table.HasCheckConstraint(
                "CK_overtime_requests_voided_work",
                """
                ("VoidedAt" IS NULL AND "VoidedByUserId" IS NULL)
                OR ("VoidedAt" IS NOT NULL AND "VoidedByUserId" IS NOT NULL
                    AND "EntryId" IS NOT NULL AND "AdjustmentMonth" IS NULL)
                """
            );
        });
        builder.HasKey(request => new { request.OrganizationId, request.Id });
        builder.HasIndex(request => new
        {
            request.OrganizationId,
            request.PersonId,
            request.WeekStart,
        });
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.Version).IsConcurrencyToken();
        builder.Property(request => request.PersonName).HasMaxLength(200);
        builder.Property(request => request.Hours).HasPrecision(4, 2);
        builder.Property(request => request.Description).HasMaxLength(2000);
        builder.Property(request => request.DecisionReason).HasMaxLength(2000);
        builder.ComplexProperty(
            request => request.Work,
            work =>
            {
                work.Property(value => value.ProjectId).HasColumnName("ProjectId");
                work.Property(value => value.ProjectName)
                    .HasColumnName("ProjectName")
                    .HasMaxLength(200);
                work.Property(value => value.ArticleName)
                    .HasColumnName("ArticleName")
                    .HasMaxLength(200);
                work.Property(value => value.WorkDate).HasColumnName("WorkDate");
                work.Property(value => value.EntryHours)
                    .HasColumnName("EntryHours")
                    .HasPrecision(4, 2);
            }
        );
        builder
            .HasOne<TimeEntryRecord>()
            .WithMany()
            .HasForeignKey(request => new { request.OrganizationId, request.EntryId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<OvertimeRequest>()
            .WithMany()
            .HasForeignKey(request => new { request.OrganizationId, request.AdvanceRequestId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
