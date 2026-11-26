using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed class DepartmentOwnershipRetirementCheck(
    ProjectsDbContext db,
    IBusinessPermissions permissions
) : IOrganizationStructureRetirementCheck
{
    public async Task EnsureCanRetireAsync(
        Guid definitionId,
        DateOnly today,
        CancellationToken cancellationToken
    )
    {
        var accounts = db.CustomerAccounts.Where(account =>
            account.OwningDepartmentId == definitionId
        );
        var projects = db.Projects.Where(project => project.OwningDepartmentId == definitionId);
        if (
            !await accounts.AnyAsync(cancellationToken)
            && !await projects.AnyAsync(cancellationToken)
        )
            return;

        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            !effective.Contains(ProjectPermissions.ManageCatalogue)
            && !effective.Contains(ProjectPermissions.ManageAssignments)
        )
            throw new OrganizationStructureRetirementBlockedException([], false);

        const int limitPerKind = 5;
        var accountReferences = await accounts
            .OrderBy(account => account.Name)
            .ThenBy(account => account.Id)
            .Select(account => new OrganizationStructureRetirementReference(
                account.Id,
                "customer-account",
                account.Name
            ))
            .Take(limitPerKind + 1)
            .ToArrayAsync(cancellationToken);
        var projectReferences = await projects
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new OrganizationStructureRetirementReference(
                project.Id,
                "project",
                project.Name
            ))
            .Take(limitPerKind + 1)
            .ToArrayAsync(cancellationToken);

        throw new OrganizationStructureRetirementBlockedException(
            [.. accountReferences.Take(limitPerKind), .. projectReferences.Take(limitPerKind)],
            accountReferences.Length > limitPerKind || projectReferences.Length > limitPerKind
        );
    }
}
