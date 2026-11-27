using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ReviewPreparationReceiptConfiguration
    : IEntityTypeConfiguration<ReviewPreparationReceipt>
{
    public void Configure(EntityTypeBuilder<ReviewPreparationReceipt> builder)
    {
        builder.ToTable("review_preparation_receipts");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.RecipientId,
            x.PersonId,
            x.TargetOn,
        });
        builder.Property(x => x.OrganizationId);
        builder.Property(x => x.RecipientId);
        builder.Property(x => x.PersonId);
        builder.Property(x => x.TargetOn);
        builder.Property(x => x.ReadAt);
        builder.Property(x => x.EmailedAt);
    }
}
