using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistPresetActivityRecord
{
    private ChecklistPresetActivityRecord() { }

    internal ChecklistPresetActivityRecord(
        Guid organizationId,
        Guid presetId,
        int position,
        ChecklistPresetActivity activity
    )
    {
        OrganizationId = organizationId;
        PresetId = presetId;
        Id = Guid.CreateVersion7();
        Position = position;
        Title = activity.Title.Trim();
        WorkingDayOffset = activity.WorkingDayOffset;
        Kind = activity.Kind;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PresetId { get; private set; }
    public Guid Id { get; private set; }
    public int Position { get; private set; }
    public string Title { get; private set; } = "";
    public int WorkingDayOffset { get; private set; }
    public ChecklistActivityKind Kind { get; private set; }
}
