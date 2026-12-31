using Umbrine.Contracts;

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

    /// <summary>Resolves only the supplied people, with their current account availability.</summary>
    /// <remarks>Absent, foreign and unapplied identities are omitted. Reads the referenced Personnel
    /// records and the memberships of their linked accounts; caller admission is checked even when
    /// nothing is requested.</remarks>
    Task<IReadOnlyList<PersonnelDirectoryEntry>> ListByIdAsync(
        IReadOnlyCollection<Guid> personIds,
        CancellationToken cancellationToken
    );

    /// <summary>Pages the available people whose recorded name contains the search text.</summary>
    /// <remarks>The trimmed search is a literal, case-insensitive substring. Results use the same
    /// recorded-name-then-ID order as <see cref="ListAsync(CancellationToken)"/>. Search,
    /// availability filtering, counting and paging run in Personnel persistence, so only the
    /// requested page of people is materialized.</remarks>
    Task<PagedResult<PersonnelDirectoryEntry>> ListAvailableAsync(
        string? search,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns when the account was last linked to the person, from Personnel history, or null when no link was recorded.</summary>
    /// <remarks>Reads history only: callers first resolve the current link through <see cref="FindByUserAsync"/>.</remarks>
    Task<DateTimeOffset?> FindAccountLinkedAtAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists account-unlink and effective membership suspension times for the supplied people.</summary>
    /// <remarks>Only the latest account's uninterrupted sequence of link/unlink records contributes.
    /// A past unlink contributes only if suspension kept the designation unavailable through relink.
    /// This history read does not establish authority or current designation availability.</remarks>
    Task<ILookup<Guid, DateTimeOffset>> ListAccountAvailabilityLossesAsync(
        Guid[] personIds,
        DateTimeOffset notBefore,
        CancellationToken cancellationToken
    );
}
