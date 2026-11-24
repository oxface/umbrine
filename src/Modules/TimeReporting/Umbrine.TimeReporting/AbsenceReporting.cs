using System.Buffers.Binary;
using System.Security.Cryptography;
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
        CancellationToken cancellationToken
    )
    {
        var peopleById = people.ToDictionary(person => person.Id);
        var peopleIds = peopleById.Keys.ToArray();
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
        if (sickness.Count == 0 && leaves.Length == 0)
            return new([], new HashSet<Guid>());

        var horizon = ReportingDeadlineSchedule.SicknessHorizon(
            settings.Deadlines,
            today,
            now,
            calendar.TimeZoneId
        );
        var policy = settings.Policy;
        var destinations = await ReadDestinationsAsync(policy, cancellationToken);
        var entries = new List<TimeEntry>();
        var peopleWithUnmappedAbsence = new HashSet<Guid>();
        foreach (var personAbsences in sickness.Concat(leaves).GroupBy(absence => absence.PersonId))
        {
            var person = peopleById[personAbsences.Key];
            var workingHours = new CalendarWorkingHours(calendar, policy.WeeklyHoursFor(person.Id));
            foreach (var absence in personAbsences)
            {
                var category = absence.Kind switch
                {
                    AbsenceKind.Sickness => AbsenceReportingCategory.Sickness,
                    AbsenceKind.Leave when absence.IsPaid => AbsenceReportingCategory.PaidLeave,
                    AbsenceKind.Leave => AbsenceReportingCategory.UnpaidLeave,
                    _ => throw new InvalidOperationException("Unsupported reporting absence kind."),
                };
                destinations.TryGetValue(category, out var attribution);
                var start = Math.Max(absence.Period.StartOn.DayNumber, range.StartsOn.DayNumber);
                var end = Math.Min(
                    (absence.Period.EndOn ?? horizon).DayNumber,
                    range.EndsOn.DayNumber
                );
                for (var day = start; day <= end; day++)
                {
                    var date = DateOnly.FromDayNumber(day);
                    var hours = absence.Period.Hours ?? workingHours.On(date);
                    if (hours == 0)
                        continue;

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

    private async Task<Dictionary<AbsenceReportingCategory, WorkAttribution>> ReadDestinationsAsync(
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
            EntryId(absence.Id, date),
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

    private static Guid EntryId(Guid absenceId, DateOnly date)
    {
        // Each source/day has the same identity across reads, corrections, and retries.
        Span<byte> bytes = stackalloc byte[20];
        absenceId.TryWriteBytes(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[16..], date.DayNumber);

        return new Guid(SHA256.HashData(bytes).AsSpan(0, 16));
    }
}
