namespace Umbrine.Projects.Contracts;

public sealed record OwningDepartment(Guid Id, string Name);

public sealed record ChangeDepartmentOwnership(Guid? DepartmentId, long ExpectedVersion);

public sealed record DepartmentOwnershipHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    OwningDepartment? Previous,
    OwningDepartment? Current
);

public sealed record DepartmentOwnershipWorkspace(
    OwningDepartment? Department,
    long Version,
    IReadOnlyList<OwningDepartment> EligibleDepartments,
    IReadOnlyList<DepartmentOwnershipHistoryEntry> History
);

public sealed class DepartmentOwnershipConflictException()
    : Exception("Department ownership changed.");
