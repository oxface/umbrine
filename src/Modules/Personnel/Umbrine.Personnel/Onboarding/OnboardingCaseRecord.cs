using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingCaseRecord
{
    private readonly List<OnboardingActivityRecord> activities = [];

    private OnboardingCaseRecord() { }

    internal OnboardingCaseRecord(
        Guid organizationId,
        Guid personId,
        Guid employmentPeriodId,
        DateOnly joiningOn,
        string presetName,
        IReadOnlyList<OnboardingActivityInput> initial
    )
    {
        OrganizationId = organizationId;
        Id = Guid.CreateVersion7();
        PersonId = personId;
        EmploymentPeriodId = employmentPeriodId;
        JoiningOn = joiningOn;
        PresetName = presetName;
        ReviseDraft(new(0, initial));
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid EmploymentPeriodId { get; private set; }
    public DateOnly JoiningOn { get; private set; }
    public string PresetName { get; private set; } = "";
    public long Version { get; private set; }
    public OnboardingState State { get; private set; } = OnboardingState.Draft;
    public IReadOnlyList<OnboardingActivityRecord> Activities => activities;

    internal void ReviseDraft(ReviseOnboardingDraft request)
    {
        RequireVersion(request.ExpectedVersion);
        RequireState(OnboardingState.Draft);
        if (
            request.Activities is not { Count: > 0 and <= 30 }
            || request.Activities.Any(item =>
                !ValidTitle(item.Title)
                || !Enum.IsDefined(item.Kind)
                || item.DueOn == default
                || item.AssigneeId == Guid.Empty
            )
        )
            throw new PersonnelValidationException("personnel.onboarding.activities-invalid");

        var retained = request
            .Activities.Where(x => x.Id.HasValue)
            .Select(x => x.Id!.Value)
            .ToArray();
        if (
            retained.Distinct().Count() != retained.Length
            || retained.Any(id => !activities.Any(item => item.Id == id))
        )
            throw new PersonnelValidationException("personnel.onboarding.activities-invalid");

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

    internal void Start(long expectedVersion)
    {
        RequireVersion(expectedVersion);
        RequireState(OnboardingState.Draft);
        if (activities.Any(activity => activity.AssigneeId is null))
            throw new PersonnelValidationException("personnel.onboarding.assignees-required");

        State = OnboardingState.Active;
        Version++;
    }

    internal bool ConfirmExternal(Guid activityId, Guid userId, DateTimeOffset at)
    {
        RequireState(OnboardingState.Active);
        var activity =
            activities.SingleOrDefault(item => item.Id == activityId && item.AssigneeId == userId)
            ?? throw new OnboardingNotFoundException();
        if (activity.Kind != OnboardingActivityKind.External)
            throw new PersonnelValidationException("personnel.onboarding.external-required");

        if (activity.CompletedAt.HasValue)
            return false;

        activity.SetCompletion(at);
        Version++;
        return true;
    }

    internal IReadOnlyList<OnboardingActivityRecord> UpdateManagerResult(
        Guid? managerPeriodId,
        DateTimeOffset at
    )
    {
        if (State != OnboardingState.Active)
            return [];

        var changed = activities
            .Where(activity =>
                activity.Kind == OnboardingActivityKind.DirectManager
                && activity.CompletedAt.HasValue != managerPeriodId.HasValue
            )
            .ToArray();
        foreach (var activity in changed)
            activity.SetCompletion(managerPeriodId.HasValue ? at : null);

        if (changed.Length > 0)
            Version++;

        return changed;
    }

    internal void Close(long expectedVersion)
    {
        RequireVersion(expectedVersion);
        RequireState(OnboardingState.Active);
        if (activities.Any(activity => activity.CompletedAt is null))
            throw new PersonnelValidationException("personnel.onboarding.incomplete");

        State = OnboardingState.Closed;
        Version++;
    }

    internal string Cancel(CancelOnboarding request)
    {
        RequireVersion(request.ExpectedVersion);
        if (State is not (OnboardingState.Active or OnboardingState.Draft))
            throw new PersonnelConflictException();

        if (request.Reason?.Trim() is not { Length: > 0 and <= 2000 } reason)
            throw new PersonnelValidationException("personnel.onboarding.reason-required");

        State = OnboardingState.Cancelled;
        Version++;
        return reason;
    }

    internal static bool ValidTitle(string? title) => title?.Trim() is { Length: > 0 and <= 160 };

    private void RequireVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new PersonnelConflictException();
    }

    private void RequireState(OnboardingState expectedState)
    {
        if (State != expectedState)
            throw new PersonnelConflictException();
    }
}
