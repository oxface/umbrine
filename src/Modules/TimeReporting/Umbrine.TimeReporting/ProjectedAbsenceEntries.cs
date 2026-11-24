using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ProjectedAbsenceEntries(
    IReadOnlyList<TimeEntry> Entries,
    IReadOnlySet<Guid> PeopleWithUnmappedAbsence
);
