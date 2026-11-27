using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed partial class ProjectCatalogueOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IPersonnelDirectory personnel,
    IOrganizationStructure organizationStructure,
    ProjectHistory history,
    TimeProvider clock
) : IProjectCatalogue, IProjectLifecycle
{
    public async Task<ProjectCatalogue> GetCatalogueAsync(CancellationToken cancellationToken)
    {
        await EnsureCanReadCatalogueAsync(cancellationToken);

        var accounts = await db
            .CustomerAccounts.AsNoTracking()
            .OrderBy(account => account.Name)
            .ThenBy(account => account.Id)
            .Select(account => new CustomerAccount(account.Id, account.Name, account.ClosedAt))
            .ToArrayAsync(cancellationToken);
        var projects = await ProjectQueries.LoadAsync(db.Projects, cancellationToken);

        return new(accounts, projects);
    }

    public async Task<CustomerAccount> CreateCustomerAccountAsync(
        CreateCustomerAccount request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var account = CustomerAccountRecord.Create(
            db.OrganizationId,
            Guid.CreateVersion7(),
            request.Name
        );
        db.CustomerAccounts.Add(account);

        var result = new CustomerAccount(account.Id, account.Name);
        await history.SaveAsync(
            "projects.customer-account.created",
            "customer-account",
            result.Id,
            result,
            cancellationToken
        );

        return result;
    }

    public async Task<Project> CreateProjectAsync(
        CreateProject request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = ProjectDefinition.Create(
            db.OrganizationId,
            Guid.CreateVersion7(),
            request.Name,
            request.CustomerAccountId
        );
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        if (project.CustomerAccountId is { } accountId)
        {
            var account = await LoadCustomerAccountAsync(accountId, cancellationToken);
            account.EnsureOpen();
        }

        db.Projects.Add(project);

        var result = ProjectQueries.ToProject(project);
        await history.SaveAsync(
            "projects.project.created",
            "project",
            project.Id,
            result,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public async Task<Project> RenameProjectAsync(
        Guid projectId,
        RenameProject request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);

        var previousName = project.Name;
        if (!project.Rename(request.Name, request.ExpectedName))
            return ProjectQueries.ToProject(project);

        try
        {
            await history.SaveAsync(
                "projects.project.renamed",
                "project",
                project.Id,
                new { PreviousName = previousName, project.Name },
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectNameConflictException();
        }

        return ProjectQueries.ToProject(project);
    }

    private async Task<ProjectDefinition> LoadProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken
    ) =>
        await db
            .Projects.Include(item => item.Articles)
            .SingleOrDefaultAsync(item => item.Id == projectId, cancellationToken)
        ?? throw new ProjectNotFoundException();

    private async Task EnsureCanManageCatalogueAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(ProjectPermissions.ManageCatalogue, cancellationToken)
        )
            throw new AccessDeniedException();
    }

    private async Task EnsureCanReadCatalogueAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            !effective.Contains(ProjectPermissions.ManageCatalogue)
            && !effective.Contains(ProjectPermissions.ManageAssignments)
        )
            throw new AccessDeniedException();
    }
}
