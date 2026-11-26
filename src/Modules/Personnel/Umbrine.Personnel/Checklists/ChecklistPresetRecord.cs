using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistPresetRecord
{
    private List<ChecklistPresetActivityRecord> activities = [];

    private ChecklistPresetRecord() { }

    internal ChecklistPresetRecord(
        Guid organizationId,
        ChecklistPurpose purpose,
        SaveChecklistPreset request
    )
    {
        OrganizationId = organizationId;
        Id = Guid.CreateVersion7();
        Purpose = purpose;
        Revise(request);
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public ChecklistPurpose Purpose { get; private set; }
    public string Name { get; private set; } = "";
    public long Version { get; private set; }
    public DepartureReason? DepartureReason { get; private set; }
    public IReadOnlyList<ChecklistPresetActivityRecord> Activities => activities.AsReadOnly();

    internal void Revise(SaveChecklistPreset request)
    {
        if (Version != request.ExpectedVersion)
            throw new PersonnelConflictException();

        if (
            request.Name?.Trim() is not { Length: > 0 and <= 120 } name
            || request.Activities is not { Count: > 0 and <= 30 }
            || request.Activities.Any(item =>
                !ChecklistCaseRecord.ValidTitle(item.Title)
                || item.WorkingDayOffset is < -90 or > 90
                || !Purpose.Supports(item.Kind)
            )
        )
            throw new PersonnelValidationException("personnel.checklist.preset-invalid");

        if (
            request.DepartureReason is { } reason
            && (Purpose != ChecklistPurpose.Offboarding || !Enum.IsDefined(reason))
        )
            throw new PersonnelValidationException(
                "personnel.checklist.preset-departure-reason-invalid"
            );

        Name = name;
        DepartureReason = request.DepartureReason;
        activities = request
            .Activities.Select(
                (item, position) =>
                    new ChecklistPresetActivityRecord(OrganizationId, Id, position, item)
            )
            .ToList();
        Version++;
    }

    internal ChecklistPreset Describe() =>
        new(
            Id,
            Version,
            Name,
            activities
                .OrderBy(item => item.Position)
                .Select(item => new ChecklistPresetActivity(
                    item.Title,
                    item.WorkingDayOffset,
                    item.Kind
                ))
                .ToArray(),
            DepartureReason
        );
}
