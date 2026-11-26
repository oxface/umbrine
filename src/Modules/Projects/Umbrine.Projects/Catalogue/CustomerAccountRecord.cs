using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed class CustomerAccountRecord : IDepartmentOwnedRecord
{
    private CustomerAccountRecord() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public string Name { get; private init; } = "";
    public Guid? OwningDepartmentId { get; private set; }
    public long OwnershipVersion { get; private set; }

    DepartmentOwnership IDepartmentOwnedRecord.Ownership =>
        new(OwningDepartmentId, OwnershipVersion);

    void IDepartmentOwnedRecord.TransferDepartment(ChangeDepartmentOwnership request)
    {
        var next = new DepartmentOwnership(OwningDepartmentId, OwnershipVersion).Transfer(request);
        OwningDepartmentId = next.DepartmentId;
        OwnershipVersion = next.Version;
    }

    internal static CustomerAccountRecord Create(Guid organizationId, Guid id, string? name) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            Name = ProjectLabels.Require(name, "projects.customer-account.name-invalid"),
        };
}
