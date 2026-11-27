using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class FirstReviewTargetConfiguration : IEntityTypeConfiguration<FirstReviewTarget>
{
    public void Configure(EntityTypeBuilder<FirstReviewTarget> builder)
    {
        builder.ToTable("first_review_targets");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
