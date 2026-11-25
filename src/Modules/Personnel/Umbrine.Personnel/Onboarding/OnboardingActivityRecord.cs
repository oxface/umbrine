using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingActivityRecord
{
    private OnboardingActivityRecord() { }

    internal OnboardingActivityRecord(
        Guid organizationId,
        Guid caseId,
        OnboardingActivityInput input
    )
    {
        OrganizationId = organizationId;
        CaseId = caseId;
        Id = Guid.CreateVersion7();
        Revise(input);
    }

    public Guid OrganizationId { get; private set; }
    public Guid CaseId { get; private set; }
    public Guid Id { get; private set; }
    public string Title { get; private set; } = "";
    public OnboardingActivityKind Kind { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public DateOnly DueOn { get; private set; }
    public int Position { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    internal void Revise(OnboardingActivityInput input)
    {
        Title = input.Title.Trim();
        Kind = input.Kind;
        AssigneeId = input.AssigneeId;
        DueOn = input.DueOn;
    }

    internal void OrderAt(int position) => Position = position;

    internal void SetCompletion(DateTimeOffset? at) => CompletedAt = at;

    internal OnboardingActivity Describe() => new(Id, Title, Kind, AssigneeId, DueOn, CompletedAt);
}
