namespace Umbrine.Personnel.Contracts;

public sealed record PersonnelDirectoryEntry(
    Guid Id,
    string Slug,
    string DisplayName,
    Guid? UserId,
    bool IsAvailable,
    Guid? ReadmissionId = null
);

/// <summary>Minimal tenant-scoped personnel identities for admitted business-module callers.</summary>
/// <remarks>Consumers enforce their operation permissions. No contact information, drafts or HR data
/// is exposed. An applied Personnel profile can exist without a linked application account.</remarks>
public interface IPersonnelDirectory
{
    /// <summary>Resolves a current applied profile linked to an active member, without exposing HR fields.</summary>
    Task<PersonnelDirectoryEntry?> FindByUserAsync(
        Guid userId,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<PersonnelDirectoryEntry>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Returns when the account was last linked to the person, from Personnel history, or null when no link was recorded.</summary>
    /// <remarks>Reads history only: callers first resolve the current link through <see cref="FindByUserAsync"/>.</remarks>
    Task<DateTimeOffset?> FindAccountLinkedAtAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists account-unlink and effective membership suspension times for the supplied people.</summary>
    /// <remarks>Only the current or most recent link contributes dates. This is a history read, not an
    /// authority check; the consumer must establish that the person's designation is unavailable.</remarks>
    Task<ILookup<Guid, DateTimeOffset>> ListAccountAvailabilityLossesAsync(
        Guid[] personIds,
        DateTimeOffset notBefore,
        CancellationToken cancellationToken
    );
}
