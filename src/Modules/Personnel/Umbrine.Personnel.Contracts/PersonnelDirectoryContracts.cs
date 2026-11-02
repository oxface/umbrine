namespace Umbrine.Personnel.Contracts;

public sealed record PersonnelDirectoryEntry(
    Guid Id,
    string Slug,
    string DisplayName,
    Guid? UserId,
    bool IsAvailable
);

/// <summary>Minimal tenant-scoped personnel identities for admitted business-module callers.</summary>
/// <remarks>Consumers enforce their operation permissions. No contact information, drafts or HR data
/// is exposed. An applied Personnel profile can exist without a linked application account.</remarks>
public interface IPersonnelDirectory
{
    Task<IReadOnlyList<PersonnelDirectoryEntry>> ListAsync(CancellationToken cancellationToken);
}
