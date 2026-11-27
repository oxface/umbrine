using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.ReportingLines;

internal sealed partial class PersonReportingTimeline
{
    private readonly List<PersonReportingLine> periods = [];

    private PersonReportingTimeline() { }

    internal PersonReportingTimeline(Guid organizationId, Guid personId)
    {
        OrganizationId = organizationId;
        PersonId = personId;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public long Version { get; private set; }
    public IReadOnlyList<PersonReportingLine> Periods => periods;

    internal PersonReportingLineChangedV1 Record(
        RecordPersonReportingLine request,
        IReadOnlyDictionary<Guid, ReportingPerson> people,
        ReportingLineGraph graph
    )
    {
        EnsureVersion(request.ExpectedVersion);
        if (request.ManagerId == PersonId)
            throw new PersonnelValidationException("personnel.reporting-line.self");
        if (!people.TryGetValue(request.ManagerId, out var manager))
            throw new PersonnelValidationException("personnel.reporting-line.manager-required");

        var dates = ReportingLineDates.Record(request.StartsOn, request.EndsOn);
        var timeline = EffectivePeriods();
        if (timeline.Any(line => line.StartsOn >= dates.StartsOn && dates.Reaches(line.StartsOn)))
            throw new PersonnelValidationException("personnel.reporting-line.overlap");

        var previous = timeline.SingleOrDefault(line => line.Dates.Includes(dates.StartsOn));
        if (previous?.ManagerId == manager.Id)
            throw new PersonnelValidationException("personnel.reporting-line.same-manager");
        if (graph.WouldCreateCycle(PersonId, manager.Id, dates))
            throw new PersonnelValidationException("personnel.reporting-line.cycle");

        var previousBefore = Describe(previous, people);
        previous?.SetEnd(dates.StartsOn.AddDays(-1));
        var line = new PersonReportingLine(
            OrganizationId,
            PersonId,
            manager.Id,
            dates,
            previousBefore
        );
        periods.Add(line);
        Version++;

        return new(null, line.Describe(manager), previousBefore, Describe(previous, people));
    }

    internal PersonReportingLineChangedV1 End(
        Guid id,
        EndPersonReportingLine request,
        DateOnly today,
        IReadOnlyDictionary<Guid, ReportingPerson> people
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var line = RequirePeriod(id);
        if (
            !line.Dates.Includes(today)
            || !line.Dates.Includes(request.EndsOn)
            || request.EndsOn == line.EndsOn
        )
            throw new PersonnelValidationException("personnel.reporting-line.end-invalid");

        var manager = people[line.ManagerId];
        var before = line.Describe(manager);
        line.SetEnd(request.EndsOn);
        Version++;
        return new(before, line.Describe(manager), null, null);
    }

    internal PersonReportingLineChangedV1 Cancel(
        Guid id,
        CancelPersonReportingLine request,
        DateOnly today,
        DateTimeOffset at,
        IReadOnlyDictionary<Guid, ReportingPerson> people,
        ReportingLineGraph graph
    )
    {
        EnsureVersion(request.ExpectedVersion);
        var line = RequirePeriod(id);
        if (line.StartsOn < today)
            throw new PersonnelValidationException("personnel.reporting-line.cancel-invalid");

        var manager = people[line.ManagerId];
        var before = line.Describe(manager);
        var timeline = EffectivePeriods();
        if (timeline.Any(item => item.PreviousPeriodId == id))
            throw new PersonnelValidationException("personnel.reporting-line.cancel-dependent");

        var previous = timeline.SingleOrDefault(item => item.Id == line.PreviousPeriodId);
        var previousBefore = Describe(previous, people);
        var restoredEnd = line.PreviousEndsOn;
        var next = timeline
            .Where(item => item.StartsOn > line.StartsOn)
            .MinBy(item => item.StartsOn);
        if (next is not null && (restoredEnd is null || restoredEnd >= next.StartsOn))
            restoredEnd = next.StartsOn.AddDays(-1);

        if (
            previous is not null
            && previous.EndsOn == line.StartsOn.AddDays(-1)
            && !graph.WouldCreateCycle(
                PersonId,
                previous.ManagerId,
                new(line.StartsOn, restoredEnd)
            )
        )
            previous.SetEnd(restoredEnd);

        line.Cancel(at);
        Version++;

        var previousAfter = Describe(previous, people);
        return previousBefore == previousAfter
            ? new(before, line.Describe(manager), null, null)
            : new(before, line.Describe(manager), previousBefore, previousAfter);
    }

    private IEnumerable<PersonReportingLine> EffectivePeriods() =>
        periods.Where(line => line.CancelledAt is null);

    private PersonReportingLine RequirePeriod(Guid id) =>
        EffectivePeriods().SingleOrDefault(line => line.Id == id)
        ?? throw new PersonnelValidationException("personnel.reporting-line.period-required");

    private void EnsureVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new PersonnelConflictException();
    }

    private static PersonReportingLinePeriod? Describe(
        PersonReportingLine? line,
        IReadOnlyDictionary<Guid, ReportingPerson> people
    ) => line?.Describe(people[line.ManagerId]);
}
