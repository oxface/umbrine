using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal sealed partial class ChecklistCases
{
    public async Task<IReadOnlyList<ChecklistPreset>> ListPresetsAsync(
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(purpose.PresetPermission(), cancellationToken);
        return await ReadPresetsAsync(cancellationToken);
    }

    public async Task<ChecklistPreset> CreatePresetAsync(
        SaveChecklistPreset request,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(purpose.PresetPermission(), cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var preset = new ChecklistPresetRecord(db.RequiredOrganization, purpose, request);
        db.ChecklistPresets.Add(preset);
        var result = preset.Describe();
        audit.Stage(
            ChecklistAudit.PresetSubject(purpose),
            preset.Id,
            $"{purpose.AuditPrefix()}.preset-created",
            result
        );
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ChecklistPreset> RevisePresetAsync(
        Guid id,
        SaveChecklistPreset request,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(purpose.PresetPermission(), cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var preset = await RequiredPresetAsync(id, cancellationToken);
        preset.Revise(request);
        var result = preset.Describe();
        audit.Stage(
            ChecklistAudit.PresetSubject(purpose),
            preset.Id,
            $"{purpose.AuditPrefix()}.preset-revised",
            result
        );
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<ChecklistPresetRecord> RequiredPresetAsync(
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db
            .ChecklistPresets.Include(item => item.Activities)
            .SingleOrDefaultAsync(
                item => item.Id == id && item.Purpose == purpose,
                cancellationToken
            )
        ?? throw new ChecklistNotFoundException();

    private async Task<ChecklistPreset[]> ReadPresetsAsync(CancellationToken cancellationToken) =>
        (
            await db
                .ChecklistPresets.AsNoTracking()
                .Include(item => item.Activities)
                .Where(item => item.Purpose == purpose)
                .OrderBy(item => item.Name)
                .ThenBy(item => item.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(item => item.Describe())
            .ToArray();
}
