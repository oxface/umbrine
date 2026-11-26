using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed partial class ProjectCatalogueOperations
{
    public async Task<ProjectManager> GetManagerAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        return await db
                .Projects.Where(project => project.Id == projectId)
                .Select(project => new ProjectManager(project.ManagerPersonId))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ProjectNotFoundException();
    }

    public async Task<ProjectManager> ConfigureManagerAsync(
        Guid projectId,
        ConfigureProjectManager request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);
        var previous = project.ManagerPersonId;
        if (
            request.PersonId is { } personId
            && !(await ListActiveLinkedPeopleAsync(cancellationToken)).Any(person =>
                person.Id == personId
            )
        )
            throw new ProjectNotFoundException();

        if (!project.ConfigureManager(request.PersonId, request.ExpectedPersonId))
            return new(previous);

        try
        {
            await history.SaveAsync(
                "projects.manager.configured",
                "project",
                project.Id,
                new { PreviousPersonId = previous, request.PersonId },
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectManagerConflictException();
        }

        return new(request.PersonId);
    }
}
