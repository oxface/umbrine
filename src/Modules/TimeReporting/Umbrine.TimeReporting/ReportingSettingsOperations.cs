using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed class ReportingSettingsOperations(
    TimeReportingDbContext db,
    IBusinessPermissions permissions,
    IOrganizationAccess organizations,
    IPersonnelDirectory personnel,
    IProjectTimeReportingDirectory projects,
    IActorContextAccessor actors,
    TimeProvider clock
) : ITimeReportingSettings
{
    public async Task<TimeReportingSettingsWorkspace> GetAsync(CancellationToken cancellationToken)
    {
        await RequireMaintainerAsync(cancellationToken);
        var settings = await db.Settings.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            ?? new OrganizationReportingSettings(db.OrganizationId);
        var internalProjects = await projects.ListInternalProjectsAsync(cancellationToken);
        var people = await personnel.ListAsync(cancellationToken);
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);

        return new(
            settings.ToSettings(),
            internalProjects
                .Select(project => new TimeReportingProject(
                    project.Id,
                    project.Name,
                    project
                        .Articles.Select(article => new TimeReportingArticle(
                            article.Id,
                            article.Name
                        ))
                        .ToArray()
                ))
                .ToArray(),
            people
                .Select(person => new ReportingTargetPerson(person.Id, person.DisplayName))
                .ToArray(),
            calendar.TimeZoneId
        );
    }

    public async Task<ReportingDeadlinePreview> PreviewDeadlineAsync(
        PreviewReportingDeadline request,
        CancellationToken cancellationToken
    )
    {
        await RequireMaintainerAsync(cancellationToken);
        ReportingDeadlineSchedule.Validate(request.Deadlines);

        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = TodayIn(calendar);
        var settings = await db.Settings.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            ?? new OrganizationReportingSettings(db.OrganizationId);
        var range = ReportingDateRange.For(request.Period, request.Date ?? today);

        var rules = settings.PreviewDeadlinesFor(request.Period, range, today, request.Deadlines);

        return new(
            range.StartsOn,
            range.EndsOn,
            ReportingDeadlineSchedule.For(rules, request.Period, range, calendar)
        );
    }

    public async Task<TimeReportingSettings> SaveAsync(
        SaveTimeReportingSettings request,
        CancellationToken cancellationToken
    )
    {
        await RequireMaintainerAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var settings = await db.Settings.SingleOrDefaultAsync(cancellationToken);
        var policy = ReportingPolicy.From(request);

        if (settings is null)
        {
            settings = new(db.OrganizationId);
            db.Settings.Add(settings);
        }

        await ValidateDirectoryReferencesAsync(policy, cancellationToken);
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var before = settings.ToSettings();
        var now = clock.GetUtcNow();
        settings.Replace(
            policy,
            request.Deadlines,
            request.ExpectedVersion,
            TodayIn(calendar),
            now
        );
        var after = settings.ToSettings();
        new EfAudit<TimeReportingDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "time-reporting",
                "time-reporting.settings.changed",
                "reporting-settings",
                db.OrganizationId.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(new { Before = before, After = after }),
                tenantKey: db.OrganizationId.ToString("D")
            )
        );

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new TimeReportingSettingsConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_settings",
                    }
            )
        {
            throw new TimeReportingSettingsConflictException();
        }

        return after;
    }

    private DateOnly TodayIn(WorkingCalendar calendar) =>
        DateOnly.FromDateTime(
            TimeZoneInfo
                .ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), calendar.TimeZoneId)
                .DateTime
        );

    private async Task ValidateDirectoryReferencesAsync(
        ReportingPolicy policy,
        CancellationToken cancellationToken
    )
    {
        if (policy.Mappings.Length > 0)
        {
            var available = await projects.ListInternalProjectsAsync(cancellationToken);
            if (
                policy.Mappings.Any(mapping =>
                    !available.Any(project =>
                        project.Id == mapping.ProjectId
                        && project.Articles.Any(article => article.Id == mapping.ArticleId)
                    )
                )
            )
                throw new TimeReportingValidationException(
                    "time-reporting.settings.mappings-invalid"
                );
        }

        if (policy.PersonalTargets.Length > 0)
        {
            var people = (await personnel.ListAsync(cancellationToken))
                .Select(person => person.Id)
                .ToHashSet();
            if (policy.PersonalTargets.Any(target => !people.Contains(target.PersonId)))
                throw new TimeReportingValidationException(
                    "time-reporting.settings.targets-invalid"
                );
        }
    }

    private async Task RequireMaintainerAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                TimeReportingPermissions.ManageSettings,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }
}
