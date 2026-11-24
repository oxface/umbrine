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
