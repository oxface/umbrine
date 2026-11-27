using Umbrine.Access.Contracts;

namespace Umbrine.Access.Structure;

internal sealed class OrganizationStructureDefinition
{
    private OrganizationStructureDefinition() { }

    internal OrganizationStructureDefinition(
        Guid organizationId,
        Guid id,
        StructureDefinitionKind kind,
        string name,
        Guid? parentId,
        string? importSourceKey
    )
    {
        OrganizationId = organizationId;
        Id = id;
        Kind = kind;
        Name = name;
        ParentId = parentId;
        ImportSourceKey = importSourceKey;
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public StructureDefinitionKind Kind { get; private set; }
    public string Name { get; private set; } = null!;
    public string? ImportSourceKey { get; private set; }
    public Guid? ParentId { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }

    internal void Revise(string name, Guid? parentId)
    {
        Name = name;
        ParentId = parentId;
    }

    internal void Archive(DateTimeOffset at) => ArchivedAt = at;

    internal StructureDefinition ToDefinition() => new(Id, Kind, Name, ParentId, ArchivedAt);
}
