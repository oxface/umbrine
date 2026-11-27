using Umbrine.Contracts;

namespace Umbrine.Personnel.Contracts;

/// <summary>Imports dated unit or location affiliations using the Personnel affiliation authority.</summary>
public interface IPersonnelAffiliationImport
{
    /// <summary>Previews the complete file against the current timelines without saving.</summary>
    Task<BaselineImportPreview> PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    );

    /// <summary>Revalidates the reviewed file and version before committing it with history.</summary>
    Task<BaselineImportPreview> ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    );
}

/// <summary>Imports dated direct-manager assignments using the Personnel reporting-line authority.</summary>
public interface IPersonnelManagerImport
{
    /// <summary>Previews the complete file, including cycles effective on the same date.</summary>
    Task<BaselineImportPreview> PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    );

    /// <summary>Revalidates the reviewed file and commits the timeline, onboarding results and history.</summary>
    Task<BaselineImportPreview> ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    );
}

public sealed record PersonAffiliationImportedV1(
    string SourceKey,
    PersonAffiliationChangedV1 Change
) : PersonHistoryDetails;

public sealed record PersonManagerImportedV1(string SourceKey, PersonReportingLineChangedV1 Change)
    : PersonHistoryDetails;
