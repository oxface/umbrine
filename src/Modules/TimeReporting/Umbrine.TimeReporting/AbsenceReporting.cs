using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed class AbsenceReporting(
    TimeReportingDbContext db,
    IAbsenceReportingSource source,
    IProjectTimeReportingDirectory projects
)
{
    internal async Task<ProjectedAbsenceEntries> ProjectAsync(
        IReadOnlyList<PersonnelDirectoryEntry> people,
        ReportingDateRange range,
        DateOnly today,
        DateTimeOffset now,
        WorkingCalendar calendar,
        OrganizationReportingSettings settings,
        IReadOnlyDictionary<Guid, PersonnelLocationTimeline> locations,
        CancellationToken cancellationToken
    )
    {
        if (people.Count == 0)
            return new([], new HashSet<Guid>());

        var peopleById = people.ToDictionary(person => person.Id);
        var peopleIds = peopleById.Keys.ToArray();
        var absences = await ListAsync(peopleIds, range, cancellationToken);
        if (absences.Length == 0)
            return new([], new HashSet<Guid>());

        var horizon = ReportingDeadlineSchedule.SicknessHorizon(
            settings.DeadlinesFor,
            today,
            now,
            calendar
        );
        var policy = settings.Policy;
        var destinations = await ReadDestinationsAsync(policy, cancellationToken);
        var entries = new List<TimeEntry>();
        var peopleWithUnmappedAbsence = new HashSet<Guid>();
        foreach (var personAbsences in absences.GroupBy(absence => absence.PersonId))
        {
            var person = peopleById[personAbsences.Key];
            var workingHours = new CalendarWorkingHours(
                calendar,
                policy.WeeklyHoursFor(person.Id),
                locations.GetValueOrDefault(person.Id)
            );
            foreach (var absence in personAbsences)
            {
                var category = CategoryOf(absence);
                destinations.TryGetValue(category, out var attribution);
                foreach (var (date, hours) in HoursWithin(absence, range, horizon, workingHours))
                {
                    if (attribution is null)
                    {
                        if (absence.Status != AbsenceStatus.Rejected)
                            peopleWithUnmappedAbsence.Add(person.Id);

                        continue;
                    }

                    entries.Add(
                        ToEntry(
                            absence,
                            person,
                            date,
                            hours,
                            category,
                            attribution,
                            absence.Period.EndOn is null && date > today
                        )
                    );
                }
            }
        }

        return new(entries, peopleWithUnmappedAbsence);
    }

    internal async Task<decimal> AcceptedActualHoursAsync(
        Guid personId,
        ReportingDateRange range,
        DateOnly today,
        CalendarWorkingHours workingHours,
        CancellationToken cancellationToken
    )
    {
        var absences = await ListAsync([personId], range, cancellationToken);
        var firstMonth = ReportingMonth.Containing(range.StartsOn).FirstDate;
        var lastMonth = ReportingMonth.Containing(range.EndsOn).FirstDate;
        var closures = await db
            .MonthClosures.AsNoTracking()
            .Where(row =>
                row.PersonId == personId
                && row.MonthStart >= firstMonth
                && row.MonthStart <= lastMonth
            )
            .ToArrayAsync(cancellationToken);
        var closedMonths = closures.Select(row => row.MonthStart).ToHashSet();
        var openHours = absences
            .Where(absence => absence.Status is AbsenceStatus.Confirmed or AbsenceStatus.Reported)
            .SelectMany(absence => HoursWithin(absence, range, today, workingHours))
            .Where(day =>
                day.Date <= today
                && !closedMonths.Contains(ReportingMonth.Containing(day.Date).FirstDate)
            )
            .Sum(day => day.Hours);
        if (closures.Length == 0)
            return openHours;

        var decisions = (
            await db
                .AbsenceReconciliations.AsNoTracking()
                .Where(row =>
                    row.PersonId == personId
                    && row.OriginalMonth >= firstMonth
                    && row.OriginalMonth <= lastMonth
                    && (
                        row.Status == AbsenceReconciliationStatus.Applied
                        || row.Status == AbsenceReconciliationStatus.Matched
                    )
                )
                .ToArrayAsync(cancellationToken)
        )
            .GroupBy(row => (row.OriginalMonth, row.AbsenceId))
            .ToDictionary(group => group.Key, group => group.MaxBy(row => row.SourceVersion)!);
        var savedHours = closures.Sum(closure =>
            closure
                .Absences.Where(entry =>
                    entry.Status == WorkEntryStatus.SourceAccepted
                    && !decisions.ContainsKey((closure.MonthStart, entry.Source.AbsenceId))
                    && CountsOn(entry.WorkDate)
                )
                .Sum(entry => entry.Hours)
        );
        var correctedHours = decisions
            .Values.SelectMany(row => row.After)
            .Where(day => CountsOn(day.WorkDate))
            .Sum(day => day.Hours);
        return openHours + savedHours + correctedHours;

        bool CountsOn(DateOnly date) =>
            date >= range.StartsOn && date <= range.EndsOn && date <= today;
    }

    private async Task<ReportableAbsence[]> ListAsync(
        Guid[] peopleIds,
        ReportingDateRange range,
        CancellationToken cancellationToken
    )
    {
        var sickness = await source.ListSicknessAsync(
            peopleIds,
            range.StartsOn,
            range.EndsOn,
            cancellationToken
        );
        var leaves = await db
            .LeaveEntries.AsNoTracking()
            .Where(entry =>
                peopleIds.Contains(entry.PersonId)
                && entry.StartsOn <= range.EndsOn
                && entry.EndsOn >= range.StartsOn
                && entry.Status != AbsenceStatus.Cancelled
            )
            .Select(entry => new ReportableAbsence(
                entry.Id,
                entry.PersonId,
                AbsenceKind.Leave,
                entry.Status,
                new(entry.StartsOn, entry.EndsOn, entry.RecordedHours),
                entry.IsPaid,
                entry.Version
            ))
            .ToArrayAsync(cancellationToken);

        return sickness.Concat(leaves).ToArray();
    }

    private static IEnumerable<(DateOnly Date, decimal Hours)> HoursWithin(
        ReportableAbsence absence,
        ReportingDateRange range,
        DateOnly ongoingEnd,
        CalendarWorkingHours workingHours
    )
    {
        var first = Math.Max(absence.Period.StartOn.DayNumber, range.StartsOn.DayNumber);
        var last = Math.Min((absence.Period.EndOn ?? ongoingEnd).DayNumber, range.EndsOn.DayNumber);
        for (var day = first; day <= last; day++)
        {
            var date = DateOnly.FromDayNumber(day);
            var hours = absence.Period.Hours ?? workingHours.On(date);
            if (hours > 0)
                yield return (date, hours);
        }
    }

    internal Task<Dictionary<AbsenceReportingCategory, WorkAttribution>> ReadDestinationsAsync(
        ReportingPolicy policy,
        CancellationToken cancellationToken
    ) => ReadDestinationsAsync(projects, policy, cancellationToken);

    internal static async Task<
        Dictionary<AbsenceReportingCategory, WorkAttribution>
    > ReadDestinationsAsync(
        IProjectTimeReportingDirectory projects,
        ReportingPolicy policy,
        CancellationToken cancellationToken
    )
    {
        if (policy.Mappings.Length == 0)
            return [];

        var internalProjects = await projects.ListInternalProjectsAsync(cancellationToken);
        var available = internalProjects.ToDictionary(project => project.Id);
        var result = new Dictionary<AbsenceReportingCategory, WorkAttribution>();

        foreach (var mapping in policy.Mappings)
        {
            if (!available.TryGetValue(mapping.ProjectId, out var project))
                continue;

            var article = project.Articles.SingleOrDefault(option =>
                option.Id == mapping.ArticleId
            );
            if (article is not null)
                result.Add(
                    mapping.Category,
                    new(project.Id, article.Id, project.Name, article.Name)
                );
        }

        return result;
    }

    private static TimeEntry ToEntry(
        ReportableAbsence absence,
        PersonnelDirectoryEntry person,
        DateOnly date,
        decimal hours,
        AbsenceReportingCategory category,
        WorkAttribution attribution,
        bool isProvisional
    ) =>
        new(
            ReportingEntryIdentity.For(absence.Id, date.DayNumber),
            person.Id,
            person.DisplayName,
            date,
            attribution.ProjectId,
            attribution.ProjectName,
            attribution.ArticleId,
            attribution.ArticleName,
            hours,
            isProvisional,
            null,
            absence.Status switch
            {
                AbsenceStatus.Pending => WorkEntryStatus.LeavePending,
                AbsenceStatus.Rejected => WorkEntryStatus.LeaveRejected,
                _ => WorkEntryStatus.SourceAccepted,
            },
            absence.Version,
            [],
            new(absence.Id, category, absence.IsPaid)
        );

    internal static AbsenceReportingCategory CategoryOf(ReportableAbsence absence) =>
        absence.Kind switch
        {
            AbsenceKind.Sickness => AbsenceReportingCategory.Sickness,
            AbsenceKind.Leave when absence.IsPaid => AbsenceReportingCategory.PaidLeave,
            AbsenceKind.Leave => AbsenceReportingCategory.UnpaidLeave,
            _ => throw new InvalidOperationException("Unsupported reporting absence kind."),
        };
}
