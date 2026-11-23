namespace Umbrine.Projects.Catalogue;

internal sealed class CustomerAccountRecord
{
    private CustomerAccountRecord() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public string Name { get; private init; } = "";

    internal static CustomerAccountRecord Create(Guid organizationId, Guid id, string? name) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            Name = ProjectLabels.Require(name, "projects.customer-account.name-invalid"),
        };
}
