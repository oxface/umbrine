using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ReviewCadenceChoiceConfiguration
    : IEntityTypeConfiguration<ReviewCadenceChoice>
{
    public void Configure(EntityTypeBuilder<ReviewCadenceChoice> builder)
    {
        builder.ToTable("review_cadence_choices");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
