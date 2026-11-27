using Umbrine.Access.Contracts;

namespace Umbrine.Access.Structure;

internal sealed partial class OrganizationStructure
{
    private readonly List<OrganizationStructureDefinition> definitions = [];

    private OrganizationStructure() { }

    internal OrganizationStructure(Guid organizationId) => OrganizationId = organizationId;

    public Guid OrganizationId { get; private set; }
    public long Version { get; private set; }
    public IReadOnlyList<OrganizationStructureDefinition> Definitions => definitions;

    internal OrganizationStructureChangedV1 Create(CreateStructureDefinition request) =>
        CreateDefinition(request, null);

    private OrganizationStructureChangedV1 CreateDefinition(
        CreateStructureDefinition request,
        string? importSourceKey
    )
    {
        EnsureVersion(request.ExpectedVersion);
        if (!Enum.IsDefined(request.Kind))
            throw new AccessValidationException("organization.structure.kind-invalid");

        var name = ReadName(request.Name, request.Kind, null);
        var id = Guid.CreateVersion7();
        ValidateParent(request.Kind, id, request.ParentId);
        var definition = new OrganizationStructureDefinition(
            OrganizationId,
            id,
            request.Kind,
            name,
            request.ParentId,
            importSourceKey
        );
        definitions.Add(definition);
        Version++;

        return new(Version, null, definition.ToDefinition());
    }

    internal OrganizationStructureChangedV1? Revise(Guid id, ReviseStructureDefinition request)
    {
        EnsureVersion(request.ExpectedVersion);
        var definition = RequireActiveDefinition(id);
        var name = ReadName(request.Name, definition.Kind, id);
        ValidateParent(definition.Kind, id, request.ParentId);
        if (definition.Name == name && definition.ParentId == request.ParentId)
            return null;

        var before = definition.ToDefinition();
        definition.Revise(name, request.ParentId);
        Version++;

        return new(Version, before, definition.ToDefinition());
    }

    internal OrganizationStructureChangedV1 Archive(
        Guid id,
        long expectedVersion,
        DateOnly today,
        DateTimeOffset at
    )
    {
        EnsureVersion(expectedVersion);
        var definition = RequireActiveDefinition(id);
        if (definitions.Any(item => item.ParentId == id && item.ArchivedAt is null))
            throw new AccessValidationException("organization.structure.has-active-children");

        if (LeadSchedule(id).Any(lead => lead.Period.Reaches(today)))
            throw new AccessValidationException("organization.structure.has-unit-leads");

        var before = definition.ToDefinition();
        definition.Archive(at);
        Version++;

        return new(Version, before, definition.ToDefinition());
    }

    internal OrganizationStructureWorkspace ToWorkspace(DateOnly today) =>
        new(
            Version,
            definitions
                .OrderBy(item => item.Kind)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Id)
                .Select(item => item.ToDefinition())
                .ToArray(),
            today,
            unitLeads
                .OrderByDescending(lead => lead.StartsOn)
                .ThenBy(lead => lead.Id)
                .Select(lead => lead.ToAssignment())
                .ToArray()
        );

    private void EnsureVersion(long expected)
    {
        if (expected != Version)
            throw new AccessConflictException();
    }

    private OrganizationStructureDefinition RequireActiveDefinition(Guid id) =>
        definitions.SingleOrDefault(item => item.Id == id && item.ArchivedAt is null)
        ?? throw new AccessValidationException("organization.structure.active-definition-required");

    private string ReadName(string? input, StructureDefinitionKind kind, Guid? id)
    {
        if (input?.Trim() is not { Length: > 0 and <= 120 } name || name.Any(char.IsControl))
            throw new AccessValidationException("organization.structure.name-invalid");

        if (
            definitions.Any(item =>
                item.Kind == kind
                && item.Id != id
                && item.ArchivedAt is null
                && string.Equals(name, item.Name, StringComparison.OrdinalIgnoreCase)
            )
        )
            throw new AccessValidationException("organization.structure.name-in-use");

        return name;
    }

    private void ValidateParent(StructureDefinitionKind kind, Guid id, Guid? parentId)
    {
        if (parentId is not { } current)
            return;

        if (kind == StructureDefinitionKind.Location)
            throw new AccessValidationException("organization.structure.parent-invalid");

        var byId = definitions.ToDictionary(item => item.Id);
        while (true)
        {
            if (current == id)
                throw new AccessValidationException("organization.structure.parent-cycle");

            if (
                !byId.TryGetValue(current, out var parent)
                || parent.Kind == StructureDefinitionKind.Location
                || parent.ArchivedAt is not null
            )
                throw new AccessValidationException("organization.structure.parent-invalid");

            if (parent.ParentId is not { } ancestor)
                return;

            current = ancestor;
        }
    }
}
