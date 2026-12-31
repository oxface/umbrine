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
        var checkpoint = await ReadCoveragePeriodAsync(period, anchorDate, cancellationToken);
        var rows = await MeasureCoverageAsync([person], checkpoint, cancellationToken);

        return new(
            checkpoint.Range.StartsOn,
            checkpoint.Range.EndsOn,
            rows.Single().Coverage,
            checkpoint.Deadline
        );
    }

    public async Task<OrganizationReportingCoverage> ListPeopleAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await RequireCoverageViewerAsync(cancellationToken);

        var checkpoint = await ReadCoveragePeriodAsync(period, anchorDate, cancellationToken);
        var linkedPeople = (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId.HasValue)
            .ToArray();
        var suspendedIds = linkedPeople
            .Where(person => !person.IsAvailable)
            .Select(person => person.Id)
            .ToArray();
        var historicalPeople =
            suspendedIds.Length == 0
                ? []
                : (await employment.ListAsync(suspendedIds, cancellationToken))
                    .Where(dates =>
                        dates.StartOn <= checkpoint.Range.EndsOn
                        && (dates.EndOn is null || dates.EndOn >= checkpoint.Range.StartsOn)
                    )
                    .Select(dates => dates.PersonId)
                    .ToHashSet();
        var visiblePeople = linkedPeople
            .Where(person => person.IsAvailable || historicalPeople.Contains(person.Id))
            .ToArray();
        var requestedOffset = page.Offset;
        var lastOffset = Math.Max(0, visiblePeople.Length - 1) / page.PageSize * page.PageSize;
        var offset = Math.Min(requestedOffset, lastOffset);
        var selectedPeople = visiblePeople.Skip(offset).Take(page.PageSize).ToArray();
        var rows = await MeasureCoverageAsync(
            selectedPeople,
            checkpoint,
            cancellationToken,
            includeReadiness: period == ReportingCoveragePeriod.Month
        );

        // Mirrors CloseAsync: a coordinator never counts pending leave for their own month, even
        // through an account that is no longer linked to the person.
        var ownPeople = (
            await personnel.ListSubjectPersonIdsAsync(UserId, cancellationToken)
        ).ToHashSet();
        var people = rows.Select(row =>
                row with
                {
                    CanCountPendingLeave =
                        row.Readiness is not null && !ownPeople.Contains(row.PersonId),
                }
            )
            .ToArray();

        return new(
            checkpoint.Today,
            checkpoint.Range.StartsOn,
            checkpoint.Range.EndsOn,
            new(people, offset / page.PageSize, page.PageSize, visiblePeople.Length),
            checkpoint.Deadline
        );
    }

    private async Task RequireCoverageViewerAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                TimeReportingPermissions.ViewCoverage,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private async Task<CoveragePeriod> ReadCoveragePeriodAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        CancellationToken cancellationToken
    )
    {
        var calendar = await organizations.GetWorkingCalendarConfigurationAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var today = TodayIn(calendar, now);
        var range = ReportingDateRange.For(period, anchorDate ?? today);
        var settings = await ReadReportingSettingsAsync(cancellationToken);
        var deadline = ReportingDeadlineSchedule.For(
            settings.DeadlinesFor(period, range),
            period,
            range,
            calendar
        );

        return new(period, range, calendar, settings, today, now, deadline);
    }

    private async Task<IReadOnlyList<PersonReportingCoverage>> MeasureCoverageAsync(
        PersonnelDirectoryEntry[] people,
        CoveragePeriod checkpoint,
        CancellationToken cancellationToken,
        bool includeReadiness = false
    )
    {
        if (people.Length == 0)
            return [];

        var personIds = people.Select(person => person.Id).ToArray();
        var range = checkpoint.Range;
        var firstMonth = ReportingMonth.Containing(range.StartsOn).FirstDate;
        var lastMonth = ReportingMonth.Containing(range.EndsOn).FirstDate;
        var cutoff = checkpoint.ElapsedCutoff;
        var closedPeriods = await db
            .MonthClosures.AsNoTracking()
            .Where(row =>
                row.MonthStart >= firstMonth
                && row.MonthStart <= lastMonth
                && personIds.Contains(row.PersonId)
            )
            .ToArrayAsync(cancellationToken);
        var closings =
            checkpoint.Kind == ReportingCoveragePeriod.Month
                ? closedPeriods.ToDictionary(row => row.PersonId)
                : [];
        var openPeople = people.Where(person => !closings.ContainsKey(person.Id)).ToArray();
        var openPersonIds = openPeople.Select(person => person.Id).ToArray();
        var monthEntries =
            includeReadiness && openPersonIds.Length > 0
                ? (
                    await ReadMonthEntriesAsync(openPersonIds, firstMonth, cancellationToken)
                ).ToLookup(row => row.PersonId)
                : null;
        var pendingOvertime =
            includeReadiness && openPersonIds.Length > 0
                ? await ReadPeopleWithPendingOvertimeAsync(openPersonIds, range, cancellationToken)
                : [];
        var pendingCorrections =
            includeReadiness && openPersonIds.Length > 0
                ? await ReadPeopleWithPendingAbsenceAdjustmentsAsync(
                    openPersonIds,
                    firstMonth,
                    cancellationToken
                )
                : [];
        var workHours = await db
            .Entries.AsNoTracking()
            .Where(entry =>
                personIds.Contains(entry.PersonId)
                && entry.MonthStart >= firstMonth
                && entry.MonthStart <= lastMonth
                && entry.Details.OriginalEntryId == null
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
                HoursByCutoff = group.Sum(entry =>
                    cutoff != null
                    && entry
                        .History.Where(item => item.Action == WorkEntryAction.Submitted)
                        .Max(item => (DateTimeOffset?)item.ActedAt) <= cutoff
                        ? entry.Details.Hours
                        : 0
                ),
            })
            .ToDictionaryAsync(row => row.PersonId, cancellationToken);
        var calendars = await ReadWorkingHoursAsync(
            checkpoint.Calendar,
            range,
            checkpoint.Settings.Policy,
            openPersonIds,
            cancellationToken
        );
        var absence = await absenceReporting.ProjectAsync(
            openPeople,
            range,
            checkpoint.Today,
            checkpoint.Now,
            checkpoint.Calendar,
            checkpoint.Settings,
            calendars,
            cancellationToken
        );
        var closedKeys = closedPeriods.Select(row => (row.PersonId, row.MonthStart)).ToHashSet();
        var names = people.ToDictionary(person => person.Id, person => person.DisplayName);
        var byPerson = absence
            .Entries.Where(entry =>
                !closedKeys.Contains(
                    (entry.PersonId, ReportingMonth.Containing(entry.WorkDate).FirstDate)
                )
            )
            .Concat(
                checkpoint.Kind == ReportingCoveragePeriod.Week
                    ? closedPeriods.SelectMany(row =>
                        row.Absences.Where(entry =>
                                entry.WorkDate >= range.StartsOn && entry.WorkDate <= range.EndsOn
                            )
                            .Select(entry => entry.ToEntry(row.PersonId, names[row.PersonId]))
                    )
                    : []
            )
            .ToLookup(entry => entry.PersonId);
        var acceptedAtCutoff = cutoff is { } cutoffTime
            ? await absenceSource.ListReportingPeriodsAtAsync(
                absence
                    .Entries.Where(entry => entry.Status == WorkEntryStatus.SourceAccepted)
                    .Select(entry => entry.AbsenceSource!.AbsenceId)
                    .Distinct()
                    .ToArray(),
                cutoffTime,
                cancellationToken
            )
            : null;
        var absenceHorizonAtCutoff = cutoff is { } asOf
            ? ReportingDeadlineSchedule.SicknessHorizon(
                checkpoint.Settings.DeadlinesFor,
                TodayIn(checkpoint.Calendar, asOf),
                asOf,
                checkpoint.Calendar
            )
            : checkpoint.Today;

        return people
            .Select(person =>
            {
                var work = workHours.GetValueOrDefault(person.Id);
                if (closings.TryGetValue(person.Id, out var closing))
                    return new PersonReportingCoverage(
                        person.Id,
                        person.DisplayName,
                        new ReportingCoverage(
                            closing.ExpectedHours,
                            closing.ApprovedWorkHours,
                            work?.ProvisionalHours ?? 0,
                            closing.AcceptedAbsenceHours,
                            closing
                                .Absences.Where(entry =>
                                    entry.Status == WorkEntryStatus.LeavePending
                                )
                                .Sum(entry => entry.Hours),
                            UnreportedHours: 0,
                            HasUnmappedAbsence: false
                        ),
                        Closing: closing.ToClosing()
                    );

                var personAbsences = byPerson[person.Id];
                var workingHours = calendars[person.Id];
                var coverage = ReportingCoverageCalculator.Measure(
                    range,
                    workingHours,
                    work?.Hours ?? 0,
                    work?.ProvisionalHours ?? 0,
                    personAbsences,
                    absence.PeopleWithUnmappedAbsence.Contains(person.Id)
                );
                var absenceByCutoff = acceptedAtCutoff is null
                    ? 0
                    : personAbsences.Sum(entry =>
                        AcceptedAbsenceHoursAtCutoff(
                            entry,
                            acceptedAtCutoff,
                            absenceHorizonAtCutoff,
                            workingHours
                        )
                    );
                var status = ReportingCoverageCalculator.DeadlineStatus(
                    coverage,
                    checkpoint.Deadline,
                    checkpoint.Now,
                    (work?.HoursByCutoff ?? 0) + absenceByCutoff
                );

                var readiness = monthEntries is null
                    ? null
                    : RestorePeriod(
                            person.Id,
                            ReportingMonth.Containing(firstMonth),
                            monthEntries[person.Id].ToArray()
                        )
                        .Assess(
                            ClosureFacts(
                                coverage,
                                pendingOvertime.Contains(person.Id),
                                pendingCorrections.Contains(person.Id)
                            )
                        );
                return new PersonReportingCoverage(
                    person.Id,
                    person.DisplayName,
                    coverage with
                    {
                        DeadlineStatus = status,
                    },
                    readiness
                );
            })
            .ToArray();
    }

    private static decimal AcceptedAbsenceHoursAtCutoff(
        TimeEntry entry,
        IReadOnlyDictionary<Guid, AbsencePeriod> acceptedAtCutoff,
        DateOnly ongoingSicknessEnd,
        CalendarWorkingHours workingHours
    )
    {
        if (
            entry.Status != WorkEntryStatus.SourceAccepted
            || !acceptedAtCutoff.TryGetValue(entry.AbsenceSource!.AbsenceId, out var period)
            || entry.WorkDate < period.StartOn
            || entry.WorkDate > (period.EndOn ?? ongoingSicknessEnd)
        )
            return 0;

        return Math.Min(entry.Hours, period.Hours ?? workingHours.On(entry.WorkDate));
    }

    private sealed record CoveragePeriod(
        ReportingCoveragePeriod Kind,
        ReportingDateRange Range,
        WorkingCalendar Calendar,
        OrganizationReportingSettings Settings,
        DateOnly Today,
        DateTimeOffset Now,
        ReportingDeadline? Deadline
    )
    {
        internal DateTimeOffset? ElapsedCutoff =>
            Deadline is { } cutoff && Now >= cutoff.DueAt ? cutoff.DueAt : null;
    }
}
