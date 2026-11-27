using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Affiliations;

internal sealed class PersonAffiliation
{
    private PersonAffiliation() { }

    internal PersonAffiliation(
        Guid organizationId,
        Guid personId,
        PersonAffiliationDefinition definition,
        AffiliationPeriod period,
        PersonAffiliationPeriod? previous,
        string? importSourceKey = null
    )
    {
        OrganizationId = organizationId;
        PersonId = personId;
        Id = Guid.CreateVersion7();
        ImportSourceKey = importSourceKey;
        DefinitionId = definition.Id;
        Kind = definition.Kind;
        StartsOn = period.StartsOn;
        EndsOn = period.EndsOn;
        PreviousPeriodId = previous?.Id;
        PreviousEndsOn = previous?.EndsOn;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid Id { get; private set; }
    public string? ImportSourceKey { get; private set; }
    public Guid DefinitionId { get; private set; }
    public PersonAffiliationKind Kind { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly? EndsOn { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public Guid? PreviousPeriodId { get; private set; }
    public DateOnly? PreviousEndsOn { get; private set; }

    internal AffiliationPeriod Period => new(StartsOn, EndsOn);

    internal void CorrectImportedPeriod(Guid targetId, DateOnly? endsOn)
    {
        DefinitionId = targetId;
        EndsOn = endsOn;
    }

    internal void SetEnd(DateOnly? endsOn) => EndsOn = endsOn;

    internal void Cancel(DateTimeOffset at) => CancelledAt = at;

    internal PersonAffiliationPeriod ToPeriod() =>
        new(Id, DefinitionId, Kind, StartsOn, EndsOn, CancelledAt);
}
