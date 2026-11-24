using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ProjectedAbsenceEntries(
    ReportingPolicy Policy,
    IReadOnlyList<TimeEntry> Entries,
    IReadOnlySet<Guid> PeopleWithUnmappedAbsence
);
