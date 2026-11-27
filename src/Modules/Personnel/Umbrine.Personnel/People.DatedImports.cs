using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Imports;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People : IPersonnelAffiliationImport, IPersonnelManagerImport
{
    Task<BaselineImportPreview> IPersonnelAffiliationImport.PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    ) => ImportAffiliationsAsync(request.Csv, null, cancellationToken);

    Task<BaselineImportPreview> IPersonnelAffiliationImport.ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    ) => ImportAffiliationsAsync(request.Csv, request.Revision ?? "", cancellationToken);

    Task<BaselineImportPreview> IPersonnelManagerImport.PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    ) => ImportManagersAsync(request.Csv, null, cancellationToken);

    Task<BaselineImportPreview> IPersonnelManagerImport.ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    ) => ImportManagersAsync(request.Csv, request.Revision ?? "", cancellationToken);

    private async Task EnsureCanImportRelationshipsAsync(
        string permission,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        if (!await permissions.IsAllowedAsync(permission, cancellationToken))
            throw new AccessDeniedException();
    }

    private Task<int> LockAffiliationChangesAsync(CancellationToken cancellationToken)
    {
        var key = OrganizationStructureChangeLock.KeyFor(db.RequiredOrganization);
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }

    private Task<Dictionary<string, PersonRow>> ReadImportedPeopleAsync(
        string[] sourceKeys,
        CancellationToken cancellationToken
    ) =>
        db
            .People.IgnoreAutoIncludes()
            .AsNoTracking()
            .Where(item =>
                item.ImportSourceKey != null
                && sourceKeys.Contains(item.ImportSourceKey)
                && item.RecordedProfile != null
            )
            .ToDictionaryAsync(item => item.ImportSourceKey!, cancellationToken);

    private static PersonRow ReadImportSubject(
        DatedRelationshipImportRow row,
        Dictionary<string, PersonRow> subjects,
        Dictionary<string, Guid> owners
    )
    {
        if (!subjects.TryGetValue(row.PersonKey, out var person))
            throw new PersonnelValidationException("import.relationship-person-missing");
        if (owners.TryGetValue(row.SourceKey, out var owner) && owner != person.Id)
            throw new PersonnelValidationException("import.relationship-identity-changed");

        return person;
    }

    private static BaselineImportAction ImportAction<T>(T? before, T after)
        where T : class =>
        before is null ? BaselineImportAction.Create
        : EqualityComparer<T>.Default.Equals(before, after) ? BaselineImportAction.Unchanged
        : BaselineImportAction.Update;

    private static void EnsureImportVersion(BaselineImportPreview preview, string revision)
    {
        if (preview.Revision is null || preview.Revision != revision)
            throw new PersonnelConflictException();
    }
}
