using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    public async Task<IReadOnlyList<AvailabilityColleague>> ListAvailabilityColleaguesAsync(
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        if (!grants.Contains(AbsencePermissions.ViewAvailability))
            return [];

        var callerId = UserId;
        var colleagueIds = (await members.ListActiveAsync(cancellationToken))
            .Where(member => member.UserId != callerId)
            .Select(member => (Guid?)member.UserId)
            .ToArray();

        return await db
            .People.AsNoTracking()
            .Where(person =>
                person.RecordedProfile != null && colleagueIds.Contains(person.LinkedUserId)
            )
            .OrderBy(person => person.RecordedProfile!.DisplayName)
            .ThenBy(person => person.Id)
            .Select(person => new AvailabilityColleague(
                person.Id,
                person.RecordedProfile!.DisplayName
            ))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ColleagueAvailabilityPeriod>> ListColleagueAvailabilityAsync(
        Guid personId,
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        if (!grants.Contains(AbsencePermissions.ViewAvailability))
            throw new AccessDeniedException();

        if (month == default || month.Day != 1)
            throw new PersonnelValidationException("personnel.absence.availability-month-invalid");

        var person = await GetPersonAsync(personId, cancellationToken);
        if (
            person.LinkedUserId is not { } linkedUserId
            || linkedUserId == UserId
            || await members.FindAsync(linkedUserId, cancellationToken) is not { IsActive: true }
        )
            throw new AbsenceNotFoundException();

        var monthEnd = new DateOnly(
            month.Year,
            month.Month,
            DateTime.DaysInMonth(month.Year, month.Month)
        );
        var today = await GetTodayAsync(cancellationToken);
        return await db
            .Absences.AsNoTracking()
            .Select(row => new
            {
                Row = row,
                EndOn = row.Period.EndOn
                    ?? (row.Period.StartOn > today ? row.Period.StartOn : today),
            })
            .Where(item =>
                item.Row.PersonId == personId
                && (
                    item.Row.Status == AbsenceStatus.Pending
                    || item.Row.Status == AbsenceStatus.Confirmed
                    || item.Row.Status == AbsenceStatus.Reported
                )
                && item.Row.Period.StartOn <= monthEnd
                && item.EndOn >= month
            )
            .OrderBy(item => item.Row.Period.StartOn)
            .ThenBy(item => item.Row.Id)
            .Select(item => new ColleagueAvailabilityPeriod(
                item.Row.Period.StartOn < month ? month : item.Row.Period.StartOn,
                item.EndOn > monthEnd ? monthEnd : item.EndOn,
                item.Row.Status == AbsenceStatus.Pending,
                item.Row.Period.Hours != null
            ))
            .ToArrayAsync(cancellationToken);
    }
}
