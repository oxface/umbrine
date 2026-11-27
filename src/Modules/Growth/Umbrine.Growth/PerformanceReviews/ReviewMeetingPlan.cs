using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class ReviewMeetingPlan
{
    private ReviewMeetingPlan() { }

    internal ReviewMeetingPlan(Guid organizationId, Guid personId)
    {
        OrganizationId = organizationId;
        PersonId = personId;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid PlannerUserId { get; private set; }
    public DateOnly? PlannedOn { get; private set; }
    public long Version { get; private set; }

    internal void Place(Guid plannerUserId, DateOnly plannedOn, long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();

        PlannerUserId = plannerUserId;
        PlannedOn = plannedOn;
        Version++;
    }

    internal void Complete()
    {
        PlannedOn = null;
        Version++;
    }
}
