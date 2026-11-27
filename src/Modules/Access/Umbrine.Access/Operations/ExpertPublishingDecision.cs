using Umbrine.Access.Contracts;

namespace Umbrine.Access.Operations;

internal sealed class ExpertPublishingDecision
{
    public Guid OrganizationId { get; init; }
    public bool Entitled { get; private set; } = true;
    public bool RolloutEligible { get; private set; } = true;
    public long Version { get; private set; }
    internal ExpertPublishingPolicy Policy => new(Entitled, RolloutEligible, Version);

    internal bool Change(ChangeExpertPublishingPolicy change)
    {
        if (Version != change.ExpectedVersion)
            throw new OperatorWriteConflictException();

        if (Entitled == change.Entitled && RolloutEligible == change.RolloutEligible)
            return false;

        Entitled = change.Entitled;
        RolloutEligible = change.RolloutEligible;
        Version++;
        return true;
    }
}
