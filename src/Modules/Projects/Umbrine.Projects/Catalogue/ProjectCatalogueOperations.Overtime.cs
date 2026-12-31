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
            AdmissionToApprove(
                CurrentAdmissionId(project.OvertimeApproverPersonId, eligible),
                project.OvertimeApproverAdmissionId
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

        var currentAdmissionId = approver?.AdmissionId;
        if (
            request.ConfirmAdmissionId is { } confirmation
            && (prior != request.PersonId || currentAdmissionId != confirmation)
        )
            throw new ProjectOvertimeApproverConflictException();

        var nextAdmissionId =
            prior != request.PersonId || request.ConfirmAdmissionId.HasValue
                ? currentAdmissionId
                : project.OvertimeApproverAdmissionId;
        var designationId = Guid.CreateVersion7(clock.GetUtcNow());
        if (
            !project.ConfigureOvertimeApprover(
                request.PersonId,
                request.ExpectedPersonId,
                nextAdmissionId,
                designationId
            )
        )
            return new(prior, AdmissionToApprove(currentAdmissionId, nextAdmissionId));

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
                    project.OvertimeApproverAdmissionId,
                },
                cancellationToken,
                occurrenceId: designationId
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectOvertimeApproverConflictException();
        }

        return new(request.PersonId, AdmissionToApprove(currentAdmissionId, nextAdmissionId));
    }
}
