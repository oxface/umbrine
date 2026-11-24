namespace Umbrine.Projects.Contracts;

public sealed record ProjectOvertimeApprover(Guid? PersonId);

public sealed record ConfigureProjectOvertimeApprover(Guid? PersonId, Guid? ExpectedPersonId);

public sealed class ProjectOvertimeApproverConflictException : Exception;
