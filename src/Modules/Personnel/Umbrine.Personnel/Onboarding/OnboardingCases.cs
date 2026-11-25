using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Onboarding;

internal sealed partial class OnboardingCases(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    IOrganizationMemberDirectory directory,
    IPersonnelResponsibilities responsibilities,
    IOrganizationAccess organizations,
    OnboardingAudit audit,
    OnboardingManagerResults managerResults,
    TimeProvider clock
) : IOnboarding, IOnboardingInbox
{
    public async Task<OnboardingWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        var employment = await LatestEmploymentAsync(personId, cancellationToken);
        var item = employment is null ? null : await CaseAsync(employment.Id, cancellationToken);
        return await WorkspaceAsync(personSlug, employment, item, cancellationToken);
    }

    public async Task<OnboardingWorkspace> CreateDraftAsync(
        string personSlug,
        CreateOnboardingDraft request,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var employment = await LatestEmploymentAsync(personId, cancellationToken);
        if (
            employment is null
            || employment.Id != request.EmploymentPeriodId
            || employment.EndOn is not null
        )
            throw new PersonnelValidationException("personnel.onboarding.employment-required");

        if (await CaseAsync(employment.Id, cancellationToken) is not null)
            throw new PersonnelConflictException();

        var preset = (await RequiredPresetAsync(request.PresetId, cancellationToken)).Describe();
        if (preset.Version != request.PresetVersion)
            throw new PersonnelConflictException();

        var calendar = new OnboardingDueDates(
            await organizations.GetWorkingCalendarAsync(cancellationToken)
        );
        var activities = preset
            .Activities.Select(activity => new OnboardingActivityInput(
                null,
                activity.Title,
                activity.Kind,
                null,
                calendar.Offset(employment.StartOn, activity.WorkingDayOffset)
            ))
            .ToArray();
        var item = new OnboardingCaseRecord(
            db.RequiredOrganization,
            personId,
            employment.Id,
            employment.StartOn,
            preset.Name,
            activities
        );
        db.OnboardingCases.Add(item);
        audit.Stage(
            OnboardingAudit.CaseSubject,
            item.Id,
            "onboarding.draft-created",
            new OnboardingAudit.Details(Note: preset.Name)
        );
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await WorkspaceAsync(personSlug, employment, item, cancellationToken);
    }

    public Task<OnboardingWorkspace> ReviseDraftAsync(
        string personSlug,
        ReviseOnboardingDraft request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            personSlug,
            async (item, token) =>
            {
                item.ReviseDraft(request);
                await EnsureActiveAssigneesAsync(item, token);
                StageCase(item, "onboarding.draft-revised");
            },
            cancellationToken
        );

    public Task<OnboardingWorkspace> StartAsync(
        string personSlug,
        ChangeOnboardingState request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            personSlug,
            async (item, token) =>
            {
                item.Start(request.ExpectedVersion);
                await EnsureActiveAssigneesAsync(item, token);
                StageCase(item, "onboarding.started");
                await managerResults.ObserveAsync(item, token);
            },
            cancellationToken
        );

    public Task<OnboardingWorkspace> CloseAsync(
        string personSlug,
        ChangeOnboardingState request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            personSlug,
            (item, _) =>
            {
                item.Close(request.ExpectedVersion);
                StageCase(item, "onboarding.closed");
                return Task.CompletedTask;
            },
            cancellationToken
        );

    public Task<OnboardingWorkspace> CancelAsync(
        string personSlug,
        CancelOnboarding request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            personSlug,
            (item, _) =>
            {
                StageCase(item, "onboarding.cancelled", item.Cancel(request));
                return Task.CompletedTask;
            },
            cancellationToken
        );

    private void StageCase(OnboardingCaseRecord item, string action, string? note = null) =>
        audit.Stage(
            OnboardingAudit.CaseSubject,
            item.Id,
            action,
            new OnboardingAudit.Details(Note: note)
        );

    private async Task<OnboardingWorkspace> ChangeAsync(
        string personSlug,
        Func<OnboardingCaseRecord, CancellationToken, Task> change,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequireCoordinatorAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);
        var employment = await LatestEmploymentAsync(personId, cancellationToken);
        var item = employment is null ? null : await CaseAsync(employment.Id, cancellationToken);
        if (item is null)
            throw new OnboardingNotFoundException();

        await change(item, cancellationToken);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await WorkspaceAsync(personSlug, employment, item, cancellationToken);
    }

    private async Task<Guid> RequireCoordinatorAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(OnboardingPermissions.Manage, cancellationToken);
        var userId = CurrentUserId();
        var personId =
            await db
                .People.Where(person => person.Slug == personSlug && person.RecordedProfile != null)
                .Select(person => (Guid?)person.Id)
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PersonNotFoundException();
        if (!await responsibilities.IsResponsibleHrAsync(personId, userId, cancellationToken))
            throw new AccessDeniedException();

        return personId;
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

    private Task<EmploymentPeriodRow?> LatestEmploymentAsync(
        Guid personId,
        CancellationToken cancellationToken
    ) =>
        db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(period => period.PersonId == personId)
            .OrderByDescending(period => period.StartOn)
            .ThenByDescending(period => period.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<OnboardingCaseRecord?> CaseAsync(
        Guid employmentPeriodId,
        CancellationToken cancellationToken
    ) =>
        db
            .OnboardingCases.Include(item => item.Activities)
            .SingleOrDefaultAsync(
                item => item.EmploymentPeriodId == employmentPeriodId,
                cancellationToken
            );

    private async Task EnsureActiveAssigneesAsync(
        OnboardingCaseRecord item,
        CancellationToken cancellationToken
    )
    {
        var active = (await directory.ListActiveAsync(cancellationToken))
            .Select(member => member.UserId)
            .ToHashSet();
        if (item.Activities.Any(activity => activity.AssigneeId is { } id && !active.Contains(id)))
            throw new PersonnelValidationException("personnel.onboarding.assignee-unavailable");
    }

    private async Task<OnboardingWorkspace> WorkspaceAsync(
        string personSlug,
        EmploymentPeriodRow? employment,
        OnboardingCaseRecord? item,
        CancellationToken cancellationToken
    )
    {
        var presets =
            employment is { EndOn: null } && item is null
                ? await ReadPresetsAsync(cancellationToken)
                : [];
        var members = item is null
            ? []
            : (await directory.ListActiveAsync(cancellationToken))
                .OrderBy(member => member.DisplayName)
                .ThenBy(member => member.UserId)
                .Select(member => new OnboardingMember(member.UserId, member.DisplayName))
                .ToArray();

        return new(
            employment is null ? null : new(employment.Id, personSlug, employment.StartOn),
            item is null ? null : await DescribeCaseAsync(item, cancellationToken),
            presets,
            members
        );
    }

    private async Task<OnboardingCase> DescribeCaseAsync(
        OnboardingCaseRecord item,
        CancellationToken cancellationToken
    )
    {
        var key = item.Id.ToString("D");
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row => row.SubjectType == OnboardingAudit.CaseSubject && row.SubjectKey == key)
            .OrderByDescending(row => row.OccurredAt)
            .ThenByDescending(row => row.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        return new(
            item.Id,
            item.Version,
            item.State,
            item.JoiningOn,
            item.PresetName,
            item.Activities.OrderBy(activity => activity.Position)
                .Select(activity => activity.Describe())
                .ToArray(),
            rows.Select(row =>
                {
                    var detail = row.Details.Deserialize<OnboardingAudit.Details>()!;
                    return new OnboardingHistoryEntry(
                        row.Id,
                        row.OccurredAt,
                        row.ActorKey!,
                        row.Action,
                        row.SchemaVersion,
                        detail.Activity,
                        detail.Note
                    );
                })
                .ToArray()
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
