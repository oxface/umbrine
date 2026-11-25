using System.Text.Json;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingPresetRecord
{
    private OnboardingPresetRecord() { }

    internal OnboardingPresetRecord(Guid organizationId, SaveOnboardingPreset request)
    {
        OrganizationId = organizationId;
        Id = Guid.CreateVersion7();
        Revise(request);
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public long Version { get; private set; }
    public JsonDocument Activities { get; private set; } = null!;

    internal void Revise(SaveOnboardingPreset request)
    {
        if (Version != request.ExpectedVersion)
            throw new PersonnelConflictException();

        if (
            request.Name?.Trim() is not { Length: > 0 and <= 120 } name
            || request.Activities is not { Count: > 0 and <= 30 }
            || request.Activities.Any(item =>
                !OnboardingCaseRecord.ValidTitle(item.Title)
                || item.WorkingDayOffset is < -90 or > 90
                || !Enum.IsDefined(item.Kind)
            )
        )
            throw new PersonnelValidationException("personnel.onboarding.preset-invalid");

        Name = name;
        Activities = JsonSerializer.SerializeToDocument(
            request.Activities.Select(item => item with { Title = item.Title.Trim() }).ToArray()
        );
        Version++;
    }

    internal OnboardingPreset Describe() =>
        new(Id, Version, Name, Activities.Deserialize<OnboardingPresetActivity[]>()!);
}
