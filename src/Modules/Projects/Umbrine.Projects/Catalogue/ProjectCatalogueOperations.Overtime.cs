using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed partial class ProjectCatalogueOperations
{
    public async Task<ProjectOvertimeApprover> GetOvertimeApproverAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        return await db
                .Projects.Where(project => project.Id == projectId)
                .Select(project => new ProjectOvertimeApprover(project.OvertimeApproverPersonId))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ProjectNotFoundException();
    }

    public async Task<ProjectOvertimeApprover> ConfigureOvertimeApproverAsync(
        Guid projectId,
        ConfigureProjectOvertimeApprover request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);
        var prior = project.OvertimeApproverPersonId;
        if (
            request.PersonId is { } personId
            && !(await ListActiveLinkedPeopleAsync(cancellationToken)).Any(person =>
                person.Id == personId
            )
        )
            throw new ProjectNotFoundException();

        if (!project.ConfigureOvertimeApprover(request.PersonId, request.ExpectedPersonId))
            return new(prior);

        try
        {
            await history.SaveAsync(
                "projects.overtime-approver.configured",
                "project",
                project.Id,
                new { PreviousPersonId = prior, request.PersonId },
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectOvertimeApproverConflictException();
        }

        return new(request.PersonId);
    }
}
