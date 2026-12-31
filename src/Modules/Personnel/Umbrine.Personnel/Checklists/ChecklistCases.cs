using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Onboarding;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Checklists;

internal sealed partial class ChecklistCases(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    IOrganizationMemberDirectory directory,
    IPersonnelResponsibilities responsibilities,
    IOrganizationAccess organizations,
    IPersonnelLocationDirectory locations,
    ChecklistAudit audit,
    OnboardingManagerResults managerResults,
    OffboardingHandoverReader handovers,
    TimeProvider clock,
    ChecklistPurpose purpose
) : IOnboarding, IOffboarding, IOnboardingInbox, IOffboardingInbox
{
    public async Task<ChecklistWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken,
        Guid? periodId = null
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        var employment = await FindEmploymentAsync(personId, periodId, cancellationToken);
        var item = employment is null ? null : await CaseAsync(employment.Id, cancellationToken);
        return await WorkspaceAsync(employment, item, cancellationToken);
    }

    internal async Task<ChecklistCaseRecord> GetDraftForAssistanceAsync(
        string personSlug,
        Guid? periodId,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        var employment = await FindEmploymentAsync(personId, periodId, cancellationToken)
            ?? throw new ChecklistNotFoundException();
        var item = await db
            .ChecklistCases.AsNoTracking()
            .Include(row => row.Activities)
            .SingleOrDefaultAsync(
                row => row.EmploymentPeriodId == employment.Id && row.Purpose == purpose,
                cancellationToken
            )
            ?? throw new ChecklistNotFoundException();
        return item.State == ChecklistState.Draft ? item : throw new PersonnelConflictException();
    }

    public async Task<ChecklistWorkspace> CreateDraftAsync(
        string personSlug,
        CreateChecklistDraft request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var employment = await FindEmploymentAsync(personId, periodId, cancellationToken);
        if (
            employment is null
            || employment.Id != request.EmploymentPeriodId
            || purpose.Anchor(employment.StartOn, employment.EndOn) is not { } anchorOn
        )
            throw new PersonnelValidationException(
                purpose == ChecklistPurpose.Offboarding
                    ? "personnel.offboarding.employment-required"
                    : "personnel.checklist.employment-required"
            );

        if (await CaseAsync(employment.Id, cancellationToken) is not null)
            throw new PersonnelConflictException();

        var preset = (await RequiredPresetAsync(request.PresetId, cancellationToken)).Describe();
        if (preset.Version != request.PresetVersion)
            throw new PersonnelConflictException();

        var calendar = await ReadDueDatesAsync(personId, cancellationToken);
        var activities = preset
            .Activities.Select(activity => new ChecklistActivityInput(
                null,
                activity.Title,
                activity.Kind,
                null,
                calendar.Offset(anchorOn, activity.WorkingDayOffset)
            ))
            .ToArray();
        var item = new ChecklistCaseRecord(
            db.RequiredOrganization,
            personId,
            employment.Id,
            purpose,
            anchorOn,
            preset.Name,
            activities,
            preset.Activities
        );
        db.ChecklistCases.Add(item);
        audit.Stage(
            ChecklistAudit.CaseSubject(purpose),
            item.Id,
            $"{purpose.AuditPrefix()}.draft-created",
            new ChecklistAudit.Details(Note: preset.Name, ActivitiesAfter: SnapshotActivities(item))
        );
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await WorkspaceAsync(employment, item, cancellationToken);
    }

    public Task<ChecklistWorkspace> ReviseDraftAsync(
        string personSlug,
        ReviseChecklistDraft request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            async (item, token) =>
            {
                var before = SnapshotActivities(item);
                item.ReviseDraft(request);
                await EnsureActiveAssigneesAsync(item, token);
                audit.Stage(
                    ChecklistAudit.CaseSubject(purpose),
                    item.Id,
                    $"{purpose.AuditPrefix()}.draft-revised",
                    new ChecklistAudit.Details(
                        ActivitiesBefore: before,
                        ActivitiesAfter: SnapshotActivities(item)
                    )
                );
            },
            periodId,
            cancellationToken
        );

    public Task<ChecklistWorkspace> ReassignActivityAsync(
        string personSlug,
        ReassignChecklistActivity request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            async (item, token) =>
            {
                await RequireCoordinatorAsync(personSlug, token);
                if (
                    await directory.FindAccessAsync(request.AssigneeId, token)
                    is not { IsActive: true }
                )
                    throw new PersonnelValidationException(
                        "personnel.checklist.assignee-unavailable"
                    );

                var before = SnapshotActivities(item);
                var activity = item.Reassign(request, clock.GetUtcNow());
                audit.Stage(
                    ChecklistAudit.CaseSubject(purpose),
                    item.Id,
                    $"{purpose.AuditPrefix()}.activity-reassigned",
                    new ChecklistAudit.Details(
                        Activity: activity.Title,
                        ActivitiesBefore: before,
                        ActivitiesAfter: SnapshotActivities(item)
                    )
                );
            },
            periodId,
            cancellationToken
        );

    public Task<ChecklistWorkspace> StartAsync(
        string personSlug,
        ChangeChecklistState request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            async (item, token) =>
            {
                item.Start(request.ExpectedVersion, clock.GetUtcNow());
                await EnsureActiveAssigneesAsync(item, token);
                StageCase(item, "started");
                if (purpose == ChecklistPurpose.Onboarding)
                    await managerResults.ObserveAsync(item, token);
            },
            periodId,
            cancellationToken
        );

    public Task<ChecklistWorkspace> CloseAsync(
        string personSlug,
        ChangeChecklistState request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            (item, _) =>
            {
                item.Close(request.ExpectedVersion);
                StageCase(item, "closed");
                return Task.CompletedTask;
            },
            periodId,
            cancellationToken
        );

    public Task<ChecklistWorkspace> CancelAsync(
        string personSlug,
        CancelChecklist request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    ) =>
        ChangeAsync(
            personSlug,
            (item, _) =>
            {
                StageCase(item, "cancelled", item.Cancel(request));
                return Task.CompletedTask;
            },
            periodId,
            cancellationToken
        );

    private static ChecklistActivity[] SnapshotActivities(ChecklistCaseRecord item) =>
        item
            .Activities.OrderBy(activity => activity.Position)
            .Select(activity => activity.Describe())
            .ToArray();

    private void StageCase(ChecklistCaseRecord item, string action, string? note = null) =>
        audit.Stage(
            ChecklistAudit.CaseSubject(purpose),
            item.Id,
            $"{purpose.AuditPrefix()}.{action}",
            new ChecklistAudit.Details(Note: note)
        );

    private async Task<ChecklistWorkspace> ChangeAsync(
        string personSlug,
        Func<ChecklistCaseRecord, CancellationToken, Task> change,
        Guid? periodId,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var employment = await FindEmploymentAsync(personId, periodId, cancellationToken);
        var item = employment is null ? null : await CaseAsync(employment.Id, cancellationToken);
        if (item is null)
            throw new ChecklistNotFoundException();

        await change(item, cancellationToken);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await WorkspaceAsync(employment, item, cancellationToken);
    }

    private async Task<Guid> RequireCoordinatorAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(purpose.ManagePermission(), cancellationToken);
        var userId = CurrentUserId();
        var person = await db
            .People.Where(person => person.Slug == personSlug && person.RecordedProfile != null)
            .Select(person => (Guid?)person.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PersonNotFoundException();
        if (
            await PeopleQueries.IsSubjectAccountAsync(db, person, userId, cancellationToken)
            || !await responsibilities.IsResponsibleHrAsync(person, userId, cancellationToken)
        )
            throw new AccessDeniedException();

        return person;
    }

    private Guid CurrentUserId()
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var id))
            throw new AccessDeniedException();

        return id;
    }

    private async Task RequirePermissionAsync(
        string permission,
        CancellationToken cancellationToken
    )
    {
        if (!await permissions.IsAllowedAsync(permission, cancellationToken))
            throw new AccessDeniedException();
    }

    private Task<EmploymentPeriodRow?> FindEmploymentAsync(
        Guid personId,
        Guid? periodId,
        CancellationToken cancellationToken
    )
    {
        var periods = db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(period => period.PersonId == personId);
        if (purpose == ChecklistPurpose.Onboarding)
            periods = periods.Where(period => period.SourceId.HasValue);

        if (periodId.HasValue || purpose == ChecklistPurpose.Offboarding)
            return periods.SingleOrDefaultAsync(period => period.Id == periodId, cancellationToken);

        return periods
            .OrderByDescending(period => period.StartOn)
            .ThenByDescending(period => period.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private Task<ChecklistCaseRecord?> CaseAsync(
        Guid employmentPeriodId,
        CancellationToken cancellationToken
    ) =>
        db
            .ChecklistCases.Include(item => item.Activities)
            .SingleOrDefaultAsync(
                item => item.EmploymentPeriodId == employmentPeriodId && item.Purpose == purpose,
                cancellationToken
            );

    private async Task EnsureActiveAssigneesAsync(
        ChecklistCaseRecord item,
        CancellationToken cancellationToken
    )
    {
        var active = (await directory.ListActiveAsync(cancellationToken))
            .Select(member => member.UserId)
            .ToHashSet();
        if (item.Activities.Any(activity => activity.AssigneeId is { } id && !active.Contains(id)))
            throw new PersonnelValidationException("personnel.checklist.assignee-unavailable");
    }

    private async Task<ChecklistWorkspace> WorkspaceAsync(
        EmploymentPeriodRow? employment,
        ChecklistCaseRecord? item,
        CancellationToken cancellationToken
    )
    {
        var draftAnchor = employment is null
            ? null
            : purpose.Anchor(employment.StartOn, employment.EndOn);
        var presets =
            draftAnchor.HasValue && item is null ? await ReadPresetsAsync(cancellationToken) : [];
        var members = item is null
            ? []
            : (await directory.ListActiveAsync(cancellationToken))
                .OrderBy(member => member.DisplayName)
                .ThenBy(member => member.UserId)
                .Select(member => new ChecklistMember(member.UserId, member.DisplayName))
                .ToArray();

        var access =
            purpose == ChecklistPurpose.Offboarding && employment is not null
                ? await ReadMembershipAccessAsync(employment.PersonId, cancellationToken)
                : null;
        var handover =
            purpose == ChecklistPurpose.Offboarding
            && employment?.EndOn is not null
            && item is null or { State: ChecklistState.Draft or ChecklistState.Active }
                ? await handovers.ReadAsync(employment.PersonId, cancellationToken)
                : null;

        return new(
            employment is null
                ? null
                : new(
                    employment.Id,
                    employment.StartOn,
                    employment.EndOn,
                    purpose == ChecklistPurpose.Offboarding ? employment.DepartureReason : null
                ),
            item?.AnchorOn ?? draftAnchor,
            item is null ? null : await DescribeCaseAsync(item, cancellationToken),
            presets,
            members,
            access,
            handover,
            await ReadProbationWarningAsync(employment, cancellationToken)
        );
    }

    private async Task<ChecklistMembershipAccess?> ReadMembershipAccessAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var userId = await db
            .People.Where(person => person.Id == personId)
            .Select(person => person.LinkedUserId)
            .SingleAsync(cancellationToken);
        if (userId is not { } linkedUser)
            return null;

        var access = await directory.FindAccessAsync(linkedUser, cancellationToken);
        return access is null ? null : new(access.IsActive, access.SuspensionAt, access.TimeZoneId);
    }

    private async Task<ChecklistCase> DescribeCaseAsync(
        ChecklistCaseRecord item,
        CancellationToken cancellationToken
    )
    {
        var key = item.Id.ToString("D");
        var subject = ChecklistAudit.CaseSubject(purpose);
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row => row.SubjectType == subject && row.SubjectKey == key)
            .OrderByDescending(row => row.OccurredAt)
            .ThenByDescending(row => row.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        return new(
            item.Id,
            item.Version,
            item.State,
            item.AnchorOn,
            item.PresetName,
            item.Activities.OrderBy(activity => activity.Position)
                .Select(activity => activity.Describe())
                .ToArray(),
            rows.Select(row =>
                {
                    var detail = row.Details.Deserialize<ChecklistAudit.Details>()!;
                    return new ChecklistHistoryEntry(
                        row.Id,
                        row.OccurredAt,
                        row.ActorKey!,
                        row.Action,
                        row.SchemaVersion,
                        detail.Activity,
                        detail.Note,
                        detail.PreviousDate,
                        detail.NewDate,
                        detail.DeadlineChanges,
                        detail.SuspensionAt,
                        detail.ActivitiesBefore,
                        detail.ActivitiesAfter
                    );
                })
                .ToArray(),
            item.AccessCutoffToReview
        );
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PersonnelConflictException();
        }
    }
}
