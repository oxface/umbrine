using System.Data;
using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed partial class ProjectCatalogueOperations
{
    private const string OwnershipChanged = "projects.department-ownership.changed";
    private const string AccountSubject = "customer-account";
    private const string ProjectSubject = "project";

    public Task<DepartmentOwnershipWorkspace> GetCustomerAccountOwnershipAsync(
        Guid accountId,
        CancellationToken cancellationToken
    ) => ReadOwnershipAsync(AccountSubject, accountId, cancellationToken);

    public Task<DepartmentOwnershipWorkspace> GetProjectOwnershipAsync(
        Guid projectId,
        CancellationToken cancellationToken
    ) => ReadOwnershipAsync(ProjectSubject, projectId, cancellationToken);

    public Task<DepartmentOwnershipWorkspace> TransferCustomerAccountOwnershipAsync(
        Guid accountId,
        ChangeDepartmentOwnership request,
        CancellationToken cancellationToken
    ) => TransferOwnershipAsync(AccountSubject, accountId, request, cancellationToken);

    public Task<DepartmentOwnershipWorkspace> TransferProjectOwnershipAsync(
        Guid projectId,
        ChangeDepartmentOwnership request,
        CancellationToken cancellationToken
    ) => TransferOwnershipAsync(ProjectSubject, projectId, request, cancellationToken);

    private async Task<DepartmentOwnershipWorkspace> ReadOwnershipAsync(
        string subject,
        Guid id,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanReadCatalogueAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        var record = await LoadOwnedRecordAsync(subject, id, cancellationToken);
        var structure = await organizationStructure.GetAsync(cancellationToken);

        return await OwnershipWorkspaceAsync(
            subject,
            id,
            record.Ownership,
            structure,
            cancellationToken
        );
    }

    private async Task<DepartmentOwnershipWorkspace> TransferOwnershipAsync(
        string subject,
        Guid id,
        ChangeDepartmentOwnership request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var key = OrganizationStructureChangeLock.KeyFor(db.OrganizationId);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );

        var record = await LoadOwnedRecordAsync(subject, id, cancellationToken);
        var before = record.Ownership;
        var structure = await organizationStructure.GetAsync(cancellationToken);
        if (
            request.DepartmentId is { } departmentId
            && !structure.Definitions.Any(definition =>
                definition.Id == departmentId && IsActiveDepartment(definition)
            )
        )
            throw new ProjectValidationException("projects.ownership.department-unavailable");

        record.TransferDepartment(request);
        if (record.Ownership != before)
        {
            history.Stage(
                OwnershipChanged,
                subject,
                id,
                new OwnershipChange(
                    FindOwner(structure, before.DepartmentId),
                    FindOwner(structure, record.Ownership.DepartmentId)
                )
            );
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new DepartmentOwnershipConflictException();
            }
        }

        var result = await OwnershipWorkspaceAsync(
            subject,
            id,
            record.Ownership,
            structure,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<IDepartmentOwnedRecord> LoadOwnedRecordAsync(
        string subject,
        Guid id,
        CancellationToken cancellationToken
    ) =>
        subject == AccountSubject
            ? await db.CustomerAccounts.SingleOrDefaultAsync(
                account => account.Id == id,
                cancellationToken
            ) ?? throw new ProjectNotFoundException()
            : await db.Projects.SingleOrDefaultAsync(project => project.Id == id, cancellationToken)
                ?? throw new ProjectNotFoundException();

    private async Task<DepartmentOwnershipWorkspace> OwnershipWorkspaceAsync(
        string subject,
        Guid id,
        DepartmentOwnership ownership,
        OrganizationStructureWorkspace structure,
        CancellationToken cancellationToken
    )
    {
        var options = structure
            .Definitions.Where(IsActiveDepartment)
            .OrderBy(definition => definition.Name)
            .ThenBy(definition => definition.Id)
            .Select(definition => new OwningDepartment(definition.Id, definition.Name))
            .ToArray();

        var subjectKey = id.ToString("D");
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row =>
                row.SubjectKey == subjectKey
                && row.SubjectType == subject
                && row.Action == OwnershipChanged
                && row.SchemaVersion == 1
            )
            .OrderByDescending(row => row.OccurredAt)
            .ThenByDescending(row => row.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        var changes = rows.Select(row =>
            {
                var detail = row.Details.Deserialize<OwnershipChange>()!;
                return new DepartmentOwnershipHistoryEntry(
                    row.Id,
                    row.OccurredAt,
                    row.ActorKey!,
                    row.Action,
                    row.SchemaVersion,
                    detail.Previous,
                    detail.Current
                );
            })
            .ToArray();

        return new(
            FindOwner(structure, ownership.DepartmentId),
            ownership.Version,
            options,
            changes
        );
    }

    private static bool IsActiveDepartment(StructureDefinition definition) =>
        definition.Kind == StructureDefinitionKind.Department && definition.ArchivedAt is null;

    private static OwningDepartment? FindOwner(
        OrganizationStructureWorkspace structure,
        Guid? id
    ) =>
        structure.Definitions.SingleOrDefault(definition => definition.Id == id) is { } owner
            ? new(owner.Id, owner.Name)
            : null;

    private sealed record OwnershipChange(OwningDepartment? Previous, OwningDepartment? Current);
}
