using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistActivityRecord
{
    private ChecklistActivityRecord() { }

    internal ChecklistActivityRecord(Guid organizationId, Guid caseId, ChecklistActivityInput input)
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
    public ChecklistActivityKind Kind { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public DateOnly DueOn { get; private set; }
    public int Position { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    internal void Revise(ChecklistActivityInput input)
    {
        Title = input.Title.Trim();
        Kind = input.Kind;
        AssigneeId = input.AssigneeId;
        DueOn = input.DueOn;
    }

    internal void OrderAt(int position) => Position = position;

    internal void SetCompletion(DateTimeOffset? at) => CompletedAt = at;

    internal ChecklistActivity Describe() => new(Id, Title, Kind, AssigneeId, DueOn, CompletedAt);
}
