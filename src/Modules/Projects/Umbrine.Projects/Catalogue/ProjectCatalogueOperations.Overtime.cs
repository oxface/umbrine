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
        var project = await LoadProjectAsync(projectId, cancellationToken);
        var eligible = await ActiveLinkedPeopleByIdAsync(cancellationToken);
        return new(
            project.OvertimeApproverPersonId,
            ReadmissionToApprove(
                CurrentReadmissionId(project.OvertimeApproverPersonId, eligible),
                project.OvertimeApproverReadmissionId
            )
        );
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
        var approver = request.PersonId is { } personId
            ? (await ListActiveLinkedPeopleAsync(cancellationToken)).SingleOrDefault(person =>
                person.Id == personId
            ) ?? throw new ProjectNotFoundException()
            : null;

        var currentReadmissionId = approver?.ReadmissionId;
        if (
            request.ConfirmReadmissionId is { } confirmation
            && (prior != request.PersonId || currentReadmissionId != confirmation)
        )
            throw new ProjectOvertimeApproverConflictException();

        var nextReadmissionId =
            prior != request.PersonId || request.ConfirmReadmissionId.HasValue
                ? currentReadmissionId
                : project.OvertimeApproverReadmissionId;
        var designationId = Guid.CreateVersion7(clock.GetUtcNow());
        if (
            !project.ConfigureOvertimeApprover(
                request.PersonId,
                request.ExpectedPersonId,
                nextReadmissionId,
                designationId
            )
        )
            return new(prior, ReadmissionToApprove(currentReadmissionId, nextReadmissionId));

        try
        {
            await history.SaveAsync(
                ProjectHistory.OvertimeApproverConfigured,
                "project",
                project.Id,
                new
                {
                    PreviousPersonId = prior,
                    request.PersonId,
                    project.OvertimeApproverReadmissionId,
                },
                cancellationToken,
                occurrenceId: designationId
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectOvertimeApproverConflictException();
        }

        return new(request.PersonId, ReadmissionToApprove(currentReadmissionId, nextReadmissionId));
    }
}
