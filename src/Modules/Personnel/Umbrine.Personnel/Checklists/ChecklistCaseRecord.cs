using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistCaseRecord
{
    private readonly List<ChecklistActivityRecord> activities = [];

    private ChecklistCaseRecord() { }

    internal ChecklistCaseRecord(
        Guid organizationId,
        Guid personId,
        Guid employmentPeriodId,
        ChecklistPurpose purpose,
        DateOnly anchorOn,
        string presetName,
        IReadOnlyList<ChecklistActivityInput> initial,
        IReadOnlyList<ChecklistPresetActivity> presetActivities
    )
    {
        OrganizationId = organizationId;
        Id = Guid.CreateVersion7();
        PersonId = personId;
        EmploymentPeriodId = employmentPeriodId;
        Purpose = purpose;
        AnchorOn = anchorOn;
        PresetName = presetName;
        ReviseDraft(new(0, initial));
        for (var index = 0; index < activities.Count; index++)
            activities[index].RetainPresetOffset(presetActivities[index].WorkingDayOffset);
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid EmploymentPeriodId { get; private set; }
    public ChecklistPurpose Purpose { get; private set; }
    public DateOnly AnchorOn { get; private set; }
    public DateTimeOffset? AccessCutoffToReview { get; private set; }
    public string PresetName { get; private set; } = "";
    public long Version { get; private set; }
    public ChecklistState State { get; private set; } = ChecklistState.Draft;
    public IReadOnlyList<ChecklistActivityRecord> Activities => activities;

    internal void ReviseDraft(ReviseChecklistDraft request)
    {
        RequireVersion(request.ExpectedVersion);
        RequireState(ChecklistState.Draft);
        if (
            request.Activities is not { Count: > 0 and <= 30 }
            || request.Activities.Any(item =>
                !ValidTitle(item.Title)
                || !Purpose.Supports(item.Kind)
                || item.DueOn == default
                || item.AssigneeId == Guid.Empty
            )
        )
            throw new PersonnelValidationException("personnel.checklist.activities-invalid");

        var retained = request
            .Activities.Where(x => x.Id.HasValue)
            .Select(x => x.Id!.Value)
            .ToArray();
        if (
            retained.Distinct().Count() != retained.Length
            || retained.Any(id => !activities.Any(item => item.Id == id))
        )
            throw new PersonnelValidationException("personnel.checklist.activities-invalid");

        activities.RemoveAll(item => !retained.Contains(item.Id));
        for (var position = 0; position < request.Activities.Count; position++)
        {
            var input = request.Activities[position];
            var activity = input.Id is { } id
                ? activities.Single(item => item.Id == id)
                : new(OrganizationId, Id, input);
            if (input.Id is null)
                activities.Add(activity);
            else
                activity.Revise(input);

            activity.OrderAt(position);
        }

        Version++;
    }

    internal void ChangeAnchor(ChangeChecklistAnchor request, DateTimeOffset? cutoff)
    {
        RequireActive(request.ExpectedVersion);
        AnchorOn = request.Date;
        AccessCutoffToReview = cutoff;
        Version++;
    }

    internal IReadOnlyList<ChecklistDeadlineChange> ProposeDeadlines(ChecklistDueDates calendar) =>
        activities
            .OrderBy(activity => activity.Position)
            .Select(activity => activity.Propose(AnchorOn, calendar))
            .OfType<ChecklistDeadlineChange>()
            .ToArray();

    internal void RequireActive(long expectedVersion)
    {
        RequireVersion(expectedVersion);
        RequireState(ChecklistState.Active);
    }

    internal IReadOnlyList<ChecklistDeadlineChange> ApplyProposedDeadlines(long expectedVersion)
    {
        RequireActive(expectedVersion);
        var pending = activities
            .Where(activity => activity.ProposedDueOn.HasValue && !activity.CompletedAt.HasValue)
            .OrderBy(activity => activity.Position)
            .ToArray();
        if (pending.Length == 0)
            throw new PersonnelConflictException();

        Version++;
        return pending.Select(activity => activity.ApplyProposal()).ToArray();
    }

    internal ChecklistDeadlineChange AdjustDeadline(AdjustChecklistDeadline request)
    {
        RequireActive(request.ExpectedVersion);
        var activity = activities.SingleOrDefault(activity => activity.Id == request.ActivityId)
            ?? throw new ChecklistNotFoundException();
        if (activity.CompletedAt.HasValue || request.DueOn == activity.DueOn)
            throw new PersonnelConflictException();
        if (request.DueOn == default)
            throw new PersonnelValidationException("personnel.checklist.deadline-invalid");

        var change = new ChecklistDeadlineChange(
            activity.Id,
            activity.Title,
            activity.DueOn,
            request.DueOn
        );
        activity.SetManualDeadline(request.DueOn);
        Version++;
        return change;
    }

    internal ChecklistActivityRecord Reassign(ReassignChecklistActivity request, DateTimeOffset at)
    {
        RequireActive(request.ExpectedVersion);
        var activity = activities.SingleOrDefault(activity => activity.Id == request.ActivityId)
            ?? throw new ChecklistNotFoundException();
        if (activity.CompletedAt.HasValue || activity.AssigneeId == request.AssigneeId)
            throw new PersonnelConflictException();

        activity.Reassign(request.AssigneeId, at);
        Version++;
        return activity;
    }

    internal void Start(long expectedVersion, DateTimeOffset at)
    {
        RequireVersion(expectedVersion);
        RequireState(ChecklistState.Draft);
        if (activities.Any(activity => activity.AssigneeId is null))
            throw new PersonnelValidationException("personnel.checklist.assignees-required");

        foreach (var activity in activities)
            activity.OpenAssignment(at);

        State = ChecklistState.Active;
        Version++;
    }

    internal bool ConfirmExternal(Guid activityId, Guid userId, DateTimeOffset at)
    {
        RequireState(ChecklistState.Active);
        var activity = activities.SingleOrDefault(item =>
            item.Id == activityId && item.AssigneeId == userId
        ) ?? throw new ChecklistNotFoundException();
        if (activity.Kind != ChecklistActivityKind.External)
            throw new PersonnelValidationException("personnel.checklist.external-required");

        if (activity.CompletedAt.HasValue)
            return false;

        activity.Complete(at);
        Version++;
        return true;
    }

    internal IReadOnlyList<ChecklistActivityRecord> UpdateManagerResult(
        Guid? managerPeriodId,
        DateTimeOffset at
    )
    {
        if (State != ChecklistState.Active)
            return [];

        var changed = activities
            .Where(activity =>
                activity.Kind == ChecklistActivityKind.DirectManager
                && activity.CompletedAt.HasValue != managerPeriodId.HasValue
            )
            .ToArray();
        foreach (var activity in changed)
        {
            if (managerPeriodId.HasValue)
                activity.Complete(at);
            else
                activity.OpenAssignment(at);
        }

        if (changed.Length > 0)
            Version++;

        return changed;
    }

    internal void Close(long expectedVersion)
    {
        RequireVersion(expectedVersion);
        RequireState(ChecklistState.Active);
        if (activities.Any(activity => activity.CompletedAt is null))
            throw new PersonnelValidationException("personnel.checklist.incomplete");

        State = ChecklistState.Closed;
        Version++;
    }

    internal string Cancel(CancelChecklist request)
    {
        RequireVersion(request.ExpectedVersion);
        if (State is not (ChecklistState.Active or ChecklistState.Draft))
            throw new PersonnelConflictException();

        if (request.Reason?.Trim() is not { Length: > 0 and <= 2000 } reason)
            throw new PersonnelValidationException("personnel.checklist.reason-required");

        State = ChecklistState.Cancelled;
        Version++;
        return reason;
    }

    internal static bool ValidTitle(string? title) => title?.Trim() is { Length: > 0 and <= 160 };

    private void RequireVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new PersonnelConflictException();
    }

    private void RequireState(ChecklistState expectedState)
    {
        if (State != expectedState)
            throw new PersonnelConflictException();
    }
}
