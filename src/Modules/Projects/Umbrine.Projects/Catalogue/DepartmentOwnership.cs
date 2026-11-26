using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal readonly record struct DepartmentOwnership(Guid? DepartmentId, long Version)
{
    internal DepartmentOwnership Transfer(ChangeDepartmentOwnership request)
    {
        if (Version != request.ExpectedVersion)
            throw new DepartmentOwnershipConflictException();

        return DepartmentId == request.DepartmentId ? this : new(request.DepartmentId, Version + 1);
    }
}

internal interface IDepartmentOwnedRecord
{
    DepartmentOwnership Ownership { get; }
    void TransferDepartment(ChangeDepartmentOwnership request);
}
