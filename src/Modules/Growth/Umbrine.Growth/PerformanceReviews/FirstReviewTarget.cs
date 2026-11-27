using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class FirstReviewTarget
{
    private FirstReviewTarget() { }

    internal FirstReviewTarget(Guid organizationId, Guid personId)
    {
        OrganizationId = organizationId;
        PersonId = personId;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public DateOnly? TargetOn { get; private set; }
    public long Version { get; private set; }

    internal void Change(DateOnly? targetOn, long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();

        TargetOn = targetOn;
        Version++;
    }
}
