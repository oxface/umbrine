using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    public async Task<IReadOnlyList<PersonUnavailability>> ListUnavailabilityAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        if (personIds.Length == 0)
            return [];

        var grants = await permissions.ListMineAsync(cancellationToken);
        var people = await db
            .People.AsNoTracking()
            .Where(person => personIds.Contains(person.Id) && person.RecordedProfile != null)
            .Select(person => new Subject(
                person.Id,
                person.LinkedUserId,
                person.ResponsibleHrUserIds
            ))
            .ToArrayAsync(cancellationToken);
        var visibleIds = people
            .Where(person => CanWorkFor(person, grants))
            .Select(person => person.Id)
            .ToArray();
        if (visibleIds.Length == 0)
            return [];

        var records = await db
            .Absences.AsNoTracking()
            .Where(row =>
                visibleIds.Contains(row.PersonId)
                && (row.Status == AbsenceStatus.Confirmed || row.Status == AbsenceStatus.Reported)
                && row.Period.StartOn <= endsOn
                && (row.Period.EndOn == null || row.Period.EndOn >= startsOn)
            )
            .OrderBy(row => row.Period.StartOn)
            .ThenBy(row => row.Id)
            .Select(row => new
            {
                row.PersonId,
                row.Period.StartOn,
                row.Period.EndOn,
                row.Period.Hours,
            })
            .ToArrayAsync(cancellationToken);
        var periods = records.ToLookup(
            row => row.PersonId,
            row => new UnavailablePeriod(
                row.StartOn < startsOn ? startsOn : row.StartOn,
                row.EndOn is { } end && end <= endsOn ? end : endsOn,
                row.Hours
            )
        );
        return visibleIds
            .Select(id => new PersonUnavailability(id, periods[id].ToArray()))
            .ToArray();
    }
}
