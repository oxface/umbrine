namespace Umbrine.Access.Contracts;

/// <summary>Checks active or planned references owned by a module before a definition is archived.</summary>
public interface IOrganizationStructureRetirementCheck
{
    Task EnsureCanRetireAsync(
        Guid definitionId,
        DateOnly today,
        CancellationToken cancellationToken
    );
}

/// <summary>Coordinates reference changes and retirement within the shared customer database.</summary>
public static class OrganizationStructureChangeLock
{
    public static string KeyFor(Guid organizationId) =>
        $"organization-structure/{organizationId:D}";
}

public sealed record OrganizationStructureRetirementReference(Guid Id, string Kind, string Name);

public sealed class OrganizationStructureRetirementBlockedException(
    IReadOnlyList<OrganizationStructureRetirementReference> references,
    bool hasMore
) : Exception("The department has project catalogue ownership that must be reassigned.")
{
    public const string Code = "organization.structure.has-project-ownership";

    public IReadOnlyList<OrganizationStructureRetirementReference> References { get; } = references;
    public bool HasMore { get; } = hasMore;
}
