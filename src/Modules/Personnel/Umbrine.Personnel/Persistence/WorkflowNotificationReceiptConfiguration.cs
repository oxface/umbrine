using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Notifications;

namespace Umbrine.Personnel.Persistence;

internal sealed class WorkflowNotificationReceiptConfiguration
    : IEntityTypeConfiguration<WorkflowNotificationReceipt>
{
    public void Configure(EntityTypeBuilder<WorkflowNotificationReceipt> builder)
    {
        builder.ToTable("workflow_notification_receipts");
        builder.HasKey(row => new
        {
            row.OrganizationId,
            row.RecipientId,
            row.SubjectId,
            row.Kind,
            row.Occurrence,
        });
        builder.Property(row => row.Kind).HasMaxLength(32);
    }
}
