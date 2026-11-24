using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<OwnReportingCoverage> GetOwnAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        CancellationToken cancellationToken
    )
    {
        var person = await GetLinkedPersonAsync(cancellationToken);
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = TodayIn(calendar);
        var range = ReportingDateRange.For(period, anchorDate ?? today);
        var rows = await MeasureCoverageAsync([person], range, today, calendar, cancellationToken);

        return new(range.StartsOn, range.EndsOn, rows.Single().Coverage);
    }

    public async Task<OrganizationReportingCoverage> ListPeopleAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                TimeReportingPermissions.ViewCoverage,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = TodayIn(calendar);
        var range = ReportingDateRange.For(period, anchorDate ?? today);
        var activePeople = (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId.HasValue && person.IsAvailable)
            .ToArray();
        var requestedOffset = page.Offset;
        var lastOffset = Math.Max(0, activePeople.Length - 1) / page.PageSize * page.PageSize;
        var offset = Math.Min(requestedOffset, lastOffset);
        var selectedPeople = activePeople.Skip(offset).Take(page.PageSize).ToArray();
        var rows = await MeasureCoverageAsync(
            selectedPeople,
            range,
            today,
            calendar,
            cancellationToken
        );

        return new(
            today,
            range.StartsOn,
            range.EndsOn,
            new(rows, offset / page.PageSize, page.PageSize, activePeople.Length)
        );
    }

    private async Task<IReadOnlyList<PersonReportingCoverage>> MeasureCoverageAsync(
        PersonnelDirectoryEntry[] people,
        ReportingDateRange range,
        DateOnly today,
        WorkingCalendar calendar,
        CancellationToken cancellationToken
    )
    {
        if (people.Length == 0)
            return [];

        var personIds = people.Select(person => person.Id).ToArray();
        var firstMonth = ReportingMonth.Containing(range.StartsOn).FirstDate;
        var lastMonth = ReportingMonth.Containing(range.EndsOn).FirstDate;
        var workHours = await db
            .Entries.AsNoTracking()
            .Where(entry =>
                personIds.Contains(entry.PersonId)
                && entry.MonthStart >= firstMonth
                && entry.MonthStart <= lastMonth
                && entry.Details.WorkDate >= range.StartsOn
                && entry.Details.WorkDate <= range.EndsOn
                && (
                    entry.Status == WorkEntryStatus.Submitted
                    || entry.Status == WorkEntryStatus.Approved
                )
            )
            .GroupBy(entry => entry.PersonId)
            .Select(group => new
            {
                PersonId = group.Key,
                Hours = group.Sum(entry => entry.Details.Hours),
                ProvisionalHours = group.Sum(entry =>
                    entry.Details.IsProvisional && entry.ConfirmedAt == null
                        ? entry.Details.Hours
                        : 0
                ),
            })
            .ToDictionaryAsync(row => row.PersonId, cancellationToken);
        var absence = await absenceReporting.ProjectAsync(
            people,
            range,
            today,
            calendar,
            cancellationToken
        );
        var byPerson = absence.Entries.ToLookup(entry => entry.PersonId);

        return people
            .Select(person =>
            {
                var work = workHours.GetValueOrDefault(person.Id);
                return new PersonReportingCoverage(
                    person.Id,
                    person.DisplayName,
                    ReportingCoverageCalculator.Measure(
                        range,
                        new(calendar, absence.Policy.WeeklyHoursFor(person.Id)),
                        work?.Hours ?? 0,
                        work?.ProvisionalHours ?? 0,
                        byPerson[person.Id],
                        absence.PeopleWithUnmappedAbsence.Contains(person.Id)
                    )
                );
            })
            .ToArray();
    }
}
