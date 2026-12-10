namespace Umbrine.Projects.Contracts;

public sealed record ProjectOvertimeApprover(Guid? PersonId, Guid? AdmissionToApprove = null);

public sealed record ConfigureProjectOvertimeApprover(
    Guid? PersonId,
    Guid? ExpectedPersonId,
    Guid? ConfirmAdmissionId = null
);

public sealed class ProjectOvertimeApproverConflictException : Exception;
