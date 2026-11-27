using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Access.Persistence;

internal sealed class WorkflowNoticeReceiptConfiguration
    : IEntityTypeConfiguration<WorkflowNoticeReceiptRow>
{
    public void Configure(EntityTypeBuilder<WorkflowNoticeReceiptRow> builder)
    {
        builder.ToTable("workflow_notice_receipts");
        builder.HasKey(row => new
        {
            row.OrganizationId,
            row.UserId,
            row.SubjectId,
            row.Kind,
            row.Occurrence,
        });
        builder.Property(row => row.Kind).HasMaxLength(80);
    }
}
