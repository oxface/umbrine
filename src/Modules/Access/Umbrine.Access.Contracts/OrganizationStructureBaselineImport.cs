using Umbrine.Contracts;

namespace Umbrine.Access.Contracts;

/// <summary>Imports structure definitions under the current organization and Manage organization structure grant.</summary>
public interface IOrganizationStructureBaselineImport
{
    /// <summary>Validates the versioned structure template and reports changes without storing input or records.</summary>
    Task<BaselineImportPreview> PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    );

    /// <summary>Revalidates the preview revision and commits changes and imported provenance atomically.</summary>
    Task<BaselineImportPreview> ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    );
}

public sealed record OrganizationStructureImportedV1(
    long Version,
    string SourceKey,
    StructureDefinition? Before,
    StructureDefinition After
) : AccessHistoryDetails(Version);
