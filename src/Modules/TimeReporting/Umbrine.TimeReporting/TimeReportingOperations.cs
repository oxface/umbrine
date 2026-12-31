using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

[WorkflowNoticeKinds(typeof(TimeReportingNoticeKinds))]
internal sealed partial class TimeReportingOperations(
    TimeReportingDbContext db,
    IPersonnelDirectory personnel,
    IPersonnelEmploymentDates employment,
    IProjectTimeReportingDirectory projects,
    IOrganizationAccess organizations,
    IPersonnelLocationDirectory personnelLocations,
    IBusinessPermissions permissions,
    AbsenceReporting absenceReporting,
    IAbsenceReportingSource absenceSource,
    IActorContextAccessor actors,
    IOptions<OvertimeRequestLimits> overtimeLimits,
    TimeProvider clock
)
    : ITimeReporting,
        ITimeReportingCoverage,
        IReportingMonthClosure,
        IAbsenceReconciliation,
        IWorkflowNoticeSource
{
    internal Guid UserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id!.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    private async Task<Dictionary<Guid, CalendarWorkingHours>> ReadWorkingHoursAsync(
        WorkingCalendar calendar,
        ReportingPolicy policy,
        Guid[] personIds,
        CancellationToken cancellationToken
    )
    {
        if (personIds.Length == 0)
            return [];

        var periods = (await employment.ListAsync(personIds, cancellationToken)).ToLookup(period =>
            period.PersonId
        );
        var locations = calendar.LocationHolidays is { Count: > 0 }
            ? await personnelLocations.ReadAsync(personIds, cancellationToken)
            : null;

        return personIds.ToDictionary(
            id => id,
            id => new CalendarWorkingHours(
                calendar,
                policy.WeeklyHoursFor(id),
                locations?.GetValueOrDefault(id),
                periods[id].ToArray()
            )
        );
    }

    public async Task<TimeReportingMonth> GetMyMonthAsync(
        DateOnly? month,
        CancellationToken cancellationToken
    )
    {
        var calendar = await organizations.GetWorkingCalendarConfigurationAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var today = TodayIn(calendar, now);
        var period = month is { } requested
            ? ReadMonth(requested)
            : ReportingMonth.Containing(today);
        var person = await personnel.FindByUserAsync(UserId, cancellationToken);
        if (person is null)
            return new(period.FirstDate, today, null, false, []);

        var reviewProjects = await projects.ListReviewedProjectIdsAsync(
            person.Id,
            cancellationToken
        );
        var overtimeProjects = await projects.ListOvertimeProjectIdsAsync(
            person.Id,
            cancellationToken
        );
        var closing = await FindMonthClosureAsync(person.Id, period.FirstDate, cancellationToken);
        var entries = await db
            .Entries.AsNoTracking()
            .Where(entry => entry.PersonId == person.Id && entry.MonthStart == period.FirstDate)
            .Include(entry => entry.History)
            .ToArrayAsync(cancellationToken);
        var reviewRoutes = closing is null
            ? await ReadOwnEntryReviewRoutesAsync(person.Id, entries, cancellationToken)
            : new Dictionary<Guid, TimeEntryReviewRoute>();
        var awaitingDesignation = await ReadEntriesAwaitingReviewerDesignationAsync(
            entries,
            cancellationToken
        );
        ProjectedAbsenceEntries absence;
        if (closing is null)
        {
            var settings = await ReadReportingSettingsAsync(cancellationToken);
            var workingHours = await ReadWorkingHoursAsync(
                calendar,
                settings.Policy,
                [person.Id],
                cancellationToken
            );
            absence = await absenceReporting.ProjectAsync(
                [person],
                ReportingDateRange.For(ReportingCoveragePeriod.Month, period.FirstDate),
                today,
                now,
                calendar,
                settings,
                workingHours,
                cancellationToken
            );
        }
        else
        {
            absence = new ProjectedAbsenceEntries(
                closing
                    .Absences.Select(entry => entry.ToEntry(person.Id, person.DisplayName))
                    .ToArray(),
                new HashSet<Guid>()
            );
        }

        var adjustments = await db
            .AbsenceReconciliations.AsNoTracking()
            .Where(proposal =>
                proposal.PersonId == person.Id
                && proposal.ReportingMonth == period.FirstDate
                && (
                    proposal.Status == AbsenceReconciliationStatus.Pending
                    || proposal.Status == AbsenceReconciliationStatus.Applied
                )
            )
            .ToArrayAsync(cancellationToken);
        var combined = entries
            .Select(entry =>
                ToOwnEntry(entry) with
                {
                    IsInClosedMonth = closing is not null,
                    ReviewRoute = reviewRoutes.GetValueOrDefault(entry.Id),
                    AwaitsReviewerDesignation = awaitingDesignation.Contains(entry.Id),
                }
            )
            .Concat(absence.Entries)
            .Concat(
                adjustments.SelectMany(item =>
                    item.ToEntries(person.DisplayName, closing is not null)
                )
            )
            .OrderBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.Id)
            .ToArray();

        return new(
            period.FirstDate,
            today,
            person.Id,
            reviewProjects.Count != 0,
            combined,
            absence.PeopleWithUnmappedAbsence.Contains(person.Id),
            overtimeProjects.Count > 0,
            closing?.ToClosing()
        );
    }

    public async Task<IReadOnlyList<TimeReportingProject>> ListMyWorkOptionsAsync(
        DateOnly workDate,
        CancellationToken cancellationToken
    )
    {
        var person = await GetLinkedPersonAsync(cancellationToken);
        var options = await projects.ListProjectsForWorkDateAsync(
            person.Id,
            workDate,
            cancellationToken
        );
        var reviewRoutes = await ReadReviewRoutesAsync(
            options.Where(project => project.Articles.Count > 0).Select(project => project.Id),
            cancellationToken
        );

        return options
            .Select(project => new TimeReportingProject(
                project.Id,
                project.Name,
                project
                    .Articles.Select(article => new TimeReportingArticle(article.Id, article.Name))
                    .ToArray(),
                reviewRoutes.GetValueOrDefault(project.Id)
            ))
            .ToArray();
    }

    /// <summary>Requires the current actor's linked reporting identity.</summary>
    internal async Task<PersonnelDirectoryEntry> GetLinkedPersonAsync(
        CancellationToken cancellationToken
    ) =>
        await personnel.FindByUserAsync(UserId, cancellationToken)
        ?? throw new TimeReportingLinkRequiredException();

    /// <summary>Gets the current date in the organization's business time zone.</summary>
    internal async Task<DateOnly> GetTodayAsync(CancellationToken cancellationToken) =>
        TodayIn(await organizations.GetWorkingCalendarAsync(cancellationToken), clock.GetUtcNow());

    private async Task<OrganizationReportingSettings> ReadReportingSettingsAsync(
        CancellationToken cancellationToken
    ) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
        ?? new OrganizationReportingSettings(db.OrganizationId);

    private static DateOnly TodayIn(WorkingCalendar calendar, DateTimeOffset now) =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, calendar.TimeZoneId).DateTime
        );

    private ReportingActor CurrentActor() => new(UserId, clock.GetUtcNow());

    internal static ReportingMonth ReadMonth(DateOnly month)
    {
        if (month.Day != 1)
            throw new TimeReportingValidationException("time-reporting.month.invalid");

        return ReportingMonth.Containing(month);
    }

    private PersonReportingMonth RestorePeriod(
        Guid personId,
        ReportingMonth month,
        params TimeEntryRecord[] entries
    ) => new(db.OrganizationId, personId, month, entries.Select(entry => entry.Restore()));

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new TimeEntryConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_entry_history",
                    }
            )
        {
            // A concurrent writer can append at the expected position before the version update is checked.
            throw new TimeEntryConflictException();
        }
    }

    private static void ApplyTransition(Action transition)
    {
        try
        {
            transition();
        }
        catch (InvalidOperationException)
        {
            throw new TimeEntryConflictException();
        }
    }
}
