using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Affiliations;

internal sealed partial class PersonAffiliationTimeline
{
    private readonly List<PersonAffiliation> periods = [];

    private PersonAffiliationTimeline() { }

    internal PersonAffiliationTimeline(Guid organizationId, Guid personId)
    {
        OrganizationId = organizationId;
        PersonId = personId;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public long Version { get; private set; }
    public IReadOnlyList<PersonAffiliation> Periods => periods;

    internal PersonAffiliationChangedV1 Record(
        PersonAffiliationDefinition definition,
        RecordPersonAffiliation request
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var range = AffiliationPeriod.Record(request.StartsOn, request.EndsOn);
        var timeline = InKind(definition.Kind);
        if (timeline.Any(item => item.StartsOn >= range.StartsOn && range.Reaches(item.StartsOn)))
            throw new PersonnelValidationException("personnel.affiliation.overlap");

        var previous = timeline.SingleOrDefault(item => item.Period.Includes(range.StartsOn));
        if (previous?.DefinitionId == definition.Id)
            throw new PersonnelValidationException("personnel.affiliation.same-definition");

        var previousBefore = previous?.ToPeriod();
        previous?.SetEnd(range.StartsOn.AddDays(-1));
        var affiliation = new PersonAffiliation(
            OrganizationId,
            PersonId,
            definition,
            range,
            previousBefore
        );
        periods.Add(affiliation);
        Version++;

        return new(
            definition.Name,
            null,
            affiliation.ToPeriod(),
            previousBefore,
            previous?.ToPeriod()
        );
    }

    internal PersonAffiliationChangedV1 End(
        Guid id,
        EndPersonAffiliation request,
        DateOnly today,
        IReadOnlyDictionary<Guid, PersonAffiliationDefinition> definitions
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var affiliation = RequirePeriod(id);
        if (
            !affiliation.Period.Includes(today)
            || !affiliation.Period.Includes(request.EndsOn)
            || request.EndsOn == affiliation.EndsOn
        )
            throw new PersonnelValidationException("personnel.affiliation.end-invalid");

        var before = affiliation.ToPeriod();
        affiliation.SetEnd(request.EndsOn);
        Version++;

        return new(
            definitions[affiliation.DefinitionId].Name,
            before,
            affiliation.ToPeriod(),
            null,
            null
        );
    }

    internal PersonAffiliationChangedV1 Cancel(
        Guid id,
        CancelPersonAffiliation request,
        DateOnly today,
        DateTimeOffset at,
        IReadOnlyDictionary<Guid, PersonAffiliationDefinition> definitions
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var affiliation = RequirePeriod(id);
        if (affiliation.StartsOn < today)
            throw new PersonnelValidationException("personnel.affiliation.cancel-invalid");

        var timeline = InKind(affiliation.Kind);
        if (timeline.Any(item => item.PreviousPeriodId == id))
            throw new PersonnelValidationException("personnel.affiliation.cancel-dependent");

        var before = affiliation.ToPeriod();
        affiliation.Cancel(at);
        var previous = timeline.SingleOrDefault(item => item.Id == affiliation.PreviousPeriodId);
        var previousBefore = previous?.ToPeriod();
        if (
            previous is not null
            && !definitions[previous.DefinitionId].IsArchived
            && previous.EndsOn == affiliation.StartsOn.AddDays(-1)
        )
        {
            var next = timeline
                .Where(item => item.StartsOn > previous.StartsOn)
                .OrderBy(item => item.StartsOn)
                .FirstOrDefault();
            var restoredEnd = affiliation.PreviousEndsOn;
            if (next is not null && (restoredEnd is null || restoredEnd >= next.StartsOn))
                restoredEnd = next.StartsOn.AddDays(-1);

            previous.SetEnd(restoredEnd);
        }

        Version++;

        return new(
            definitions[affiliation.DefinitionId].Name,
            before,
            affiliation.ToPeriod(),
            previousBefore,
            previous?.ToPeriod()
        );
    }

    private void EnsureVersion(long expected)
    {
        if (Version != expected)
            throw new PersonnelConflictException();
    }

    private IEnumerable<PersonAffiliation> InKind(PersonAffiliationKind kind) =>
        periods.Where(item => item.Kind == kind && item.CancelledAt is null);

    private PersonAffiliation RequirePeriod(Guid id) =>
        periods.SingleOrDefault(item => item.Id == id && item.CancelledAt is null)
        ?? throw new PersonnelValidationException("personnel.affiliation.period-required");
}
