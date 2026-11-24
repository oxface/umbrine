using Umbrine.Access.Contracts;

namespace Umbrine.Access.Structure;

internal sealed class OrganizationUnitLead
{
    private OrganizationUnitLead() { }

    internal OrganizationUnitLead(
        Guid organizationId,
        Guid unitId,
        UnitLeadCandidate person,
        string? title,
        UnitLeadPeriod period,
        UnitLeadAssignment? previous
    )
    {
        OrganizationId = organizationId;
        Id = Guid.CreateVersion7();
        UnitId = unitId;
        PersonId = person.Id;
        PersonName = person.DisplayName;
        Title = title;
        StartsOn = period.StartsOn;
        EndsOn = period.EndsOn;
        PreviousLeadId = previous?.Id;
        PreviousEndsOn = previous?.EndsOn;
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid UnitId { get; private set; }
    public Guid PersonId { get; private set; }
    public string PersonName { get; private set; } = null!;
    public string? Title { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly? EndsOn { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public Guid? PreviousLeadId { get; private set; }
    public DateOnly? PreviousEndsOn { get; private set; }

    internal UnitLeadPeriod Period => new(StartsOn, EndsOn);

    internal void End(DateOnly? date) => EndsOn = date;

    internal void Cancel(DateTimeOffset at) => CancelledAt = at;

    internal UnitLeadAssignment ToAssignment() =>
        new(Id, UnitId, PersonId, PersonName, Title, StartsOn, EndsOn, CancelledAt);
}
