using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

internal sealed class ReviewMeetingPlanConfiguration : IEntityTypeConfiguration<ReviewMeetingPlan>
{
    public void Configure(EntityTypeBuilder<ReviewMeetingPlan> builder)
    {
        builder.ToTable("review_meeting_plans");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.PlannerUserId,
            x.PlannedOn,
        });
    }
}
