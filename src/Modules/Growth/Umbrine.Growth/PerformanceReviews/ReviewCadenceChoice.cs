using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class ReviewCadenceChoice
{
    private ReviewCadenceChoice() { }

    internal ReviewCadenceChoice(Guid organizationId, Guid personId)
    {
        OrganizationId = organizationId;
        PersonId = personId;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid? AssignmentId { get; private set; }
    public long Version { get; private set; }

    internal void Choose(Guid? assignmentId, long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();

        AssignmentId = assignmentId;
        Version++;
    }
}
