using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Onboarding;

internal sealed partial class OnboardingCases
{
    public async Task<IReadOnlyList<OnboardingPreset>> ListPresetsAsync(
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(OnboardingPermissions.MaintainPresets, cancellationToken);
        return await ReadPresetsAsync(cancellationToken);
    }

    public async Task<OnboardingPreset> CreatePresetAsync(
        SaveOnboardingPreset request,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(OnboardingPermissions.MaintainPresets, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var preset = new OnboardingPresetRecord(db.RequiredOrganization, request);
        db.OnboardingPresets.Add(preset);
        var result = preset.Describe();
        audit.Stage(OnboardingAudit.PresetSubject, preset.Id, "onboarding.preset-created", result);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<OnboardingPreset> RevisePresetAsync(
        Guid id,
        SaveOnboardingPreset request,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(OnboardingPermissions.MaintainPresets, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var preset = await RequiredPresetAsync(id, cancellationToken);
        preset.Revise(request);
        var result = preset.Describe();
        audit.Stage(OnboardingAudit.PresetSubject, preset.Id, "onboarding.preset-revised", result);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<OnboardingPresetRecord> RequiredPresetAsync(
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db.OnboardingPresets.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new OnboardingNotFoundException();

    private async Task<OnboardingPreset[]> ReadPresetsAsync(CancellationToken cancellationToken) =>
        (
            await db
                .OnboardingPresets.AsNoTracking()
                .OrderBy(item => item.Name)
                .ThenBy(item => item.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(item => item.Describe())
            .ToArray();
}
