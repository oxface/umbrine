using Umbrine.Contracts;

namespace Umbrine.Personnel.Contracts;

/// <summary>Imports recorded Personnel profiles under the current organization and Manage people grant.</summary>
public interface IPersonnelBaselineImport
{
    /// <summary>Validates the versioned people template and reports changes without storing input or records.</summary>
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

public sealed record PersonProfileImportedV1(
    long Version,
    string SourceKey,
    PersonProfile? Before,
    PersonProfile After
) : PersonHistoryDetails;
