using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using Umbrine.Contracts;

namespace Umbrine.Access.Structure;

internal sealed partial class OrganizationStructureOperations
{
    public async Task<BaselineImportPreview> PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(OrganizationStructurePermissions.Manage, cancellationToken);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        await using var snapshot = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        var structure =
            await ImportStructure(db)
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    row => row.OrganizationId == member.OrganizationId,
                    cancellationToken
                )
            ?? new(member.OrganizationId);
        var (preview, _) = structure.PrepareBaselineImport(request.Csv);
        await snapshot.CommitAsync(cancellationToken);

        return preview;
    }

    public async Task<BaselineImportPreview> ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(OrganizationStructurePermissions.Manage, cancellationToken);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var structure = await ImportStructure(db)
            .SingleOrDefaultAsync(
                row => row.OrganizationId == member.OrganizationId,
                cancellationToken
            );
        var newStructure = structure is null;
        structure ??= new(member.OrganizationId);
        var (preview, changes) = structure.PrepareBaselineImport(request.Csv);
        if (preview.Revision is null || preview.Revision != request.Revision)
            throw new AccessConflictException();

        if (newStructure)
            db.OrganizationStructures.Add(structure);

        foreach (var change in changes)
            AccessAudit.Stage(
                db,
                actors.Current,
                clock,
                change.After.Id,
                member.OrganizationId,
                change
            );

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_organization_structures"
                            or "ux_structure_definitions_import_source_key",
                    }
            )
        {
            throw new AccessConflictException();
        }

        return preview;
    }

    public async Task<IReadOnlyList<ImportedStructureDefinition>> ResolveAsync(
        string[] sourceKeys,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        return await db.Set<OrganizationStructureDefinition>()
            .AsNoTracking()
            .Where(item =>
                item.OrganizationId == member.OrganizationId
                && item.ImportSourceKey != null
                && sourceKeys.Contains(item.ImportSourceKey)
            )
            .Select(item => new ImportedStructureDefinition(
                item.ImportSourceKey!,
                new StructureDefinition(
                    item.Id,
                    item.Kind,
                    item.Name,
                    item.ParentId,
                    item.ArchivedAt
                )
            ))
            .ToArrayAsync(cancellationToken);
    }

    private static IQueryable<OrganizationStructure> ImportStructure(AccessDbContext db) =>
        db.OrganizationStructures.Include(row => row.Definitions).AsSingleQuery();
}
