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
    public int? PresetWorkingDayOffset { get; private set; }
    public DateOnly? ProposedDueOn { get; private set; }
    public int Position { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? AssignmentOpenedAt { get; private set; }
    public long AssignmentOccurrence { get; private set; }

    internal void OpenAssignment(DateTimeOffset at)
    {
        CompletedAt = null;
        AssignmentOpenedAt = at;
        AssignmentOccurrence++;
    }

    internal void Reassign(Guid assigneeId, DateTimeOffset at)
    {
        AssigneeId = assigneeId;
        OpenAssignment(at);
    }

    internal void Revise(ChecklistActivityInput input)
    {
        Title = input.Title.Trim();
        Kind = input.Kind;
        AssigneeId = input.AssigneeId;
        if (DueOn != input.DueOn)
            SetManualDeadline(input.DueOn);
    }

    internal void RetainPresetOffset(int offset) => PresetWorkingDayOffset = offset;

    internal void SetManualDeadline(DateOnly date)
    {
        DueOn = date;
        PresetWorkingDayOffset = null;
        ProposedDueOn = null;
    }

    internal ChecklistDeadlineChange? Propose(DateOnly anchor, ChecklistDueDates calendar)
    {
        ProposedDueOn = null;
        if (CompletedAt.HasValue || PresetWorkingDayOffset is not { } offset)
            return null;

        var date = calendar.Offset(anchor, offset);
        if (date == DueOn)
            return null;

        ProposedDueOn = date;
        return new(Id, Title, DueOn, date);
    }

    internal ChecklistDeadlineChange ApplyProposal()
    {
        var date = ProposedDueOn!.Value;
        var change = new ChecklistDeadlineChange(Id, Title, DueOn, date);
        DueOn = date;
        ProposedDueOn = null;
        return change;
    }

    internal void OrderAt(int position) => Position = position;

    internal void Complete(DateTimeOffset at)
    {
        CompletedAt = at;
        ProposedDueOn = null;
    }

    internal ChecklistActivity Describe() =>
        new(Id, Title, Kind, AssigneeId, DueOn, CompletedAt, ProposedDueOn);
}
