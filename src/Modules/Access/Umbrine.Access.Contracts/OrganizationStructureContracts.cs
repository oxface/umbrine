using System.Text.Json.Serialization;

namespace Umbrine.Access.Contracts;

public static class OrganizationStructurePermissions
{
    public const string Manage = "organization.structure.manage";
    public const string AssignUnitLeads = "organization.structure.assign-unit-leads";
}

[JsonConverter(typeof(JsonStringEnumConverter<StructureDefinitionKind>))]
public enum StructureDefinitionKind
{
    Department = 1,
    BusinessUnit = 2,
    Location = 3,
}

public sealed record StructureDefinition(
    Guid Id,
    StructureDefinitionKind Kind,
    string Name,
    Guid? ParentId,
    DateTimeOffset? ArchivedAt
);

public sealed record OrganizationStructureWorkspace(
    long Version,
    IReadOnlyList<StructureDefinition> Definitions,
    DateOnly Today,
    IReadOnlyList<UnitLeadAssignment> UnitLeads
);

public sealed record CreateStructureDefinition(
    StructureDefinitionKind Kind,
    string Name,
    Guid? ParentId,
    long ExpectedVersion
);

public sealed record ReviseStructureDefinition(string Name, Guid? ParentId, long ExpectedVersion);

public sealed record ArchiveStructureDefinition(long ExpectedVersion);

/// <summary>Reads and manages unit and location definitions in the admitted organization.</summary>
public interface IOrganizationStructure
{
    /// <summary>Lists current and archived definitions for an active organization member.</summary>
    Task<OrganizationStructureWorkspace> GetAsync(CancellationToken cancellationToken);

    /// <summary>Creates a definition for a caller with explicit structure-management authority.</summary>
    Task<OrganizationStructureWorkspace> CreateAsync(
        CreateStructureDefinition request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises an active definition at the expected structure version.</summary>
    Task<OrganizationStructureWorkspace> ReviseAsync(
        Guid id,
        ReviseStructureDefinition request,
        CancellationToken cancellationToken
    );

    /// <summary>Archives an active definition while retaining its identity and old references.</summary>
    Task<OrganizationStructureWorkspace> ArchiveAsync(
        Guid id,
        ArchiveStructureDefinition request,
        CancellationToken cancellationToken
    );
}
