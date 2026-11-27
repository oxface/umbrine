using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal sealed class CustomerAccountRecord : IDepartmentOwnedRecord
{
    private CustomerAccountRecord() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public string Name { get; private set; } = "";
    public string? ImportSourceKey { get; private init; }
    public Guid? OwningDepartmentId { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public long OwnershipVersion { get; private set; }

    DepartmentOwnership IDepartmentOwnedRecord.Ownership =>
        new(OwningDepartmentId, OwnershipVersion);

    void IDepartmentOwnedRecord.TransferDepartment(ChangeDepartmentOwnership request)
    {
        var next = new DepartmentOwnership(OwningDepartmentId, OwnershipVersion).Transfer(request);
        OwningDepartmentId = next.DepartmentId;
        OwnershipVersion = next.Version;
    }

    internal void EnsureOpen()
    {
        if (ClosedAt is not null)
            throw new ProjectValidationException("projects.customer-account.closed");
    }

    internal bool Close(bool hasActiveProjects, DateTimeOffset now)
    {
        if (ClosedAt is not null)
            return false;
        if (hasActiveProjects)
            throw new ProjectValidationException("projects.customer-account.active-projects");

        ClosedAt = now;
        return true;
    }

    internal void CorrectImportedName(string name)
    {
        EnsureOpen();
        Name = ProjectLabels.Require(name, "projects.customer-account.name-invalid");
    }

    internal static CustomerAccountRecord Create(
        Guid organizationId,
        Guid id,
        string? name,
        string? importSourceKey = null
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            ImportSourceKey = importSourceKey,
            Name = ProjectLabels.Require(name, "projects.customer-account.name-invalid"),
        };
}
