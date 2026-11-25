using System.Data;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel;

internal sealed partial class People : IPersonReportingLines
{
    async Task<PersonReportingLineWorkspace> IPersonReportingLines.GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        var canManage = await MayManageReportingLinesAsync(cancellationToken);
        var today = (await organizationStructure.GetAsync(cancellationToken)).Today;
        await using var snapshot = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        var person = await GetRequiredPersonAsync(personSlug, cancellationToken);
        var timeline = await db
            .ReportingTimelines.AsNoTracking()
            .Include(item => item.Periods)
            .SingleOrDefaultAsync(item => item.PersonId == person.Id, cancellationToken);
        var referencedManagerIds =
            timeline?.Periods.Select(line => line.ManagerId).Distinct().ToArray() ?? [];
        var managerRows = RecordedPeopleForReporting()
            .Where(item =>
                item.Id != person.Id && (canManage || referencedManagerIds.Contains(item.Id))
            );
        var managers = await ReportingPeople(managerRows)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var result = await ReportingWorkspaceAsync(
            person.Id,
            timeline,
            today,
            managers,
            canManage && person.RecordedProfile is not null,
            cancellationToken
        );
        await snapshot.CommitAsync(cancellationToken);
        return result;
    }

    Task<PersonReportingLineWorkspace> IPersonReportingLines.RecordAsync(
        string personSlug,
        RecordPersonReportingLine request,
        CancellationToken cancellationToken
    ) =>
        ChangeReportingLineAsync(
            personSlug,
            async (timeline, people, today, token) =>
                timeline.Record(
                    request,
                    people,
                    await LoadReportingGraphAsync(timeline.PersonId, request.StartsOn, token)
                ),
            cancellationToken
        );

    Task<PersonReportingLineWorkspace> IPersonReportingLines.EndAsync(
        string personSlug,
        Guid periodId,
        EndPersonReportingLine request,
        CancellationToken cancellationToken
    ) =>
        ChangeReportingLineAsync(
            personSlug,
            (timeline, people, today, _) =>
                Task.FromResult(timeline.End(periodId, request, today, people)),
            cancellationToken
        );

    Task<PersonReportingLineWorkspace> IPersonReportingLines.CancelAsync(
        string personSlug,
        Guid periodId,
        CancelPersonReportingLine request,
        CancellationToken cancellationToken
    ) =>
        ChangeReportingLineAsync(
            personSlug,
            async (timeline, people, today, token) =>
                timeline.Cancel(
                    periodId,
                    request,
                    today,
                    clock.GetUtcNow(),
                    people,
                    await LoadReportingGraphAsync(timeline.PersonId, today, token)
                ),
            cancellationToken
        );

    private async Task<PersonReportingLineWorkspace> ChangeReportingLineAsync(
        string personSlug,
        Func<
            PersonReportingTimeline,
            IReadOnlyDictionary<Guid, ReportingPerson>,
            DateOnly,
            CancellationToken,
            Task<PersonReportingLineChangedV1>
        > change,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        if (!await MayManageReportingLinesAsync(cancellationToken))
            throw new AccessDeniedException();

        // Opposing transfers can change different aggregates. Check the graph and commit under one
        // organization-scoped lock so neither write validates against a superseded graph.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var key = $"personnel-reporting-lines/{db.RequiredOrganization:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );

        var person = await GetRequiredPersonAsync(personSlug, cancellationToken);
        if (person.RecordedProfile is null)
            throw new PersonnelValidationException(
                "personnel.reporting-line.recorded-person-required"
            );

        var today = (await organizationStructure.GetAsync(cancellationToken)).Today;
        var managerRows = RecordedPeopleForReporting().Where(item => item.Id != person.Id);
        var managers = await ReportingPeople(managerRows)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var existing = await db
            .ReportingTimelines.Include(item => item.Periods)
            .SingleOrDefaultAsync(item => item.PersonId == person.Id, cancellationToken);
        var timeline = existing ?? new(person.OrganizationId, person.Id);
        var audit = await change(timeline, managers, today, cancellationToken);
        if (existing is null)
            db.ReportingTimelines.Add(timeline);

        StageHistoryEntry(person, "person.reporting-line-changed", audit);
        await SaveChangesAsync(cancellationToken);
        var result = await ReportingWorkspaceAsync(
            person.Id,
            timeline,
            today,
            managers,
            true,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private Task<bool> MayManageReportingLinesAsync(CancellationToken cancellationToken) =>
        permissions.IsAllowedAsync(PersonnelPermissions.ManageReportingLines, cancellationToken);

    private IQueryable<PersonRow> RecordedPeopleForReporting() =>
        db.People.AsNoTracking().Where(item => item.RecordedProfile != null);

    private static IQueryable<ReportingPerson> ReportingPeople(IQueryable<PersonRow> people) =>
        people.Select(item => new ReportingPerson(
            item.Id,
            item.Slug,
            item.RecordedProfile!.DisplayName
        ));

    private async Task<ReportingLineGraph> LoadReportingGraphAsync(
        Guid personId,
        DateOnly from,
        CancellationToken cancellationToken
    ) =>
        new(
            await db
                .ReportingLines.AsNoTracking()
                .Where(line =>
                    line.PersonId != personId
                    && line.CancelledAt == null
                    && (line.EndsOn == null || line.EndsOn >= from)
                )
                .ToArrayAsync(cancellationToken)
        );

    private async Task<PersonReportingLineWorkspace> ReportingWorkspaceAsync(
        Guid personId,
        PersonReportingTimeline? timeline,
        DateOnly today,
        Dictionary<Guid, ReportingPerson> managers,
        bool canManage,
        CancellationToken cancellationToken
    )
    {
        var periods =
            timeline
                ?.Periods.OrderByDescending(line => line.StartsOn)
                .ThenBy(line => line.Id)
                .Select(line => line.Describe(managers[line.ManagerId]))
                .ToArray()
            ?? [];
        var directReportIds = db
            .ReportingLines.Where(line =>
                line.ManagerId == personId
                && line.CancelledAt == null
                && line.StartsOn <= today
                && (line.EndsOn == null || line.EndsOn >= today)
            )
            .Select(line => line.PersonId);
        var reportRows = RecordedPeopleForReporting()
            .Where(item => directReportIds.Contains(item.Id))
            .OrderBy(item => item.RecordedProfile!.DisplayName)
            .ThenBy(item => item.Id);
        var reports = await ReportingPeople(reportRows).ToArrayAsync(cancellationToken);
        var eligible = canManage
            ? managers.Values.OrderBy(item => item.DisplayName).ThenBy(item => item.Id).ToArray()
            : [];

        return new(timeline?.Version ?? 0, today, periods, eligible, reports);
    }
}
