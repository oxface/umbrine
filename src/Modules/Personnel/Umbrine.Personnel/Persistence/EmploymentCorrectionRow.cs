using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal enum EmploymentCorrectionResolution
{
    Applied = 1,
    Withdrawn = 2,
}

internal sealed class EmploymentCorrectionRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid PersonId { get; init; }
    public Guid PeriodId { get; init; }
    public DateOnly PreviousStartOn { get; init; }
    public ExistingEmploymentSource PreviousSource { get; init; }
    public DateOnly? PreviousEndOn { get; init; }
    public DateOnly ProposedStartOn { get; init; }
    public ExistingEmploymentSource ProposedSource { get; init; }
    public required string EvidenceReference { get; init; }
    public required string Reason { get; init; }
    public Guid ProposedBy { get; init; }
    public DateTimeOffset ProposedAt { get; init; }
    public EmploymentCorrectionResolution? Resolution { get; private set; }
    public Guid? ResolvedBy { get; private set; }

    internal VerifiedEmploymentFacts Before => new(PreviousStartOn, PreviousSource);
    internal VerifiedEmploymentFacts Proposed => new(ProposedStartOn, ProposedSource);

    internal void Resolve(EmploymentCorrectionResolution resolution, Guid actor)
    {
        Resolution = resolution;
        ResolvedBy = actor;
    }
}
