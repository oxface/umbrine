using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Absence;

namespace Umbrine.Personnel.Persistence;

internal sealed class LeaveNotificationReceiptConfiguration
    : IEntityTypeConfiguration<LeaveNotificationReceipt>
{
    public void Configure(EntityTypeBuilder<LeaveNotificationReceipt> builder)
    {
        builder.ToTable("leave_notification_receipts");
        builder.HasKey(row => new
        {
            row.OrganizationId,
            row.RecipientId,
            row.AbsenceId,
            row.Kind,
            row.Occurrence,
        });
        builder
            .HasOne<AbsenceRecord>()
            .WithMany()
            .HasForeignKey(row => new { row.OrganizationId, row.AbsenceId });
        builder.Property(row => row.Kind).HasConversion<string>().HasMaxLength(32);
    }
}
