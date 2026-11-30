namespace Umbrine.Projects.Contracts;

public sealed record ProjectOvertimeApprover(Guid? PersonId, Guid? ReadmissionToApprove = null);

public sealed record ConfigureProjectOvertimeApprover(
    Guid? PersonId,
    Guid? ExpectedPersonId,
    Guid? ConfirmReadmissionId = null
);

public sealed class ProjectOvertimeApproverConflictException : Exception;
