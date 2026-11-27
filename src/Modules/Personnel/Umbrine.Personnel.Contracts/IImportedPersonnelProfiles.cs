namespace Umbrine.Personnel.Contracts;

public sealed record ImportedPersonnelProfile(string SourceKey, Guid Id, string DisplayName);

/// <summary>Resolves recorded Personnel profiles by source key in the admitted organization.</summary>
/// <remarks>Consumers enforce the authority for their own operation.</remarks>
public interface IImportedPersonnelProfiles
{
    /// <summary>Returns only matched recorded identities and their display names.</summary>
    Task<IReadOnlyList<ImportedPersonnelProfile>> ResolveAsync(
        string[] sourceKeys,
        CancellationToken cancellationToken
    );
}
