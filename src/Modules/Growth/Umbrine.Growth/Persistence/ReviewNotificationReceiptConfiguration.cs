using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ReviewNotificationReceiptConfiguration
    : IEntityTypeConfiguration<ReviewNotificationReceipt>
{
    public void Configure(EntityTypeBuilder<ReviewNotificationReceipt> builder)
    {
        builder.ToTable("review_notification_receipts");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.RecipientId,
            x.Kind,
            x.SubjectId,
            x.Occurrence,
        });
        builder.Property(x => x.OrganizationId);
        builder.Property(x => x.RecipientId);
        builder.Property(x => x.Kind).HasMaxLength(32).IsRequired();
        builder.Property(x => x.SubjectId);
        builder.Property(x => x.Occurrence).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ReadAt);
        builder.Property(x => x.EmailedAt);
    }
}
