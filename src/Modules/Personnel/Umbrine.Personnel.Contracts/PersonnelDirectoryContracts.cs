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

    /// <summary>Lists the people the account is or has ever been linked to.</summary>
    /// <remarks>For separation-of-duties checks that must refuse a record's subject: Personnel history
    /// retains every link, so an unlink or relink never removes a person from this list. Self-service
    /// features keep resolving the current link through <see cref="FindByUserAsync"/>. The list
    /// covers draft and applied people and does not establish authority.</remarks>
    Task<IReadOnlyList<Guid>> ListSubjectPersonIdsAsync(
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Finds when each binding's current, continuous unavailability began.</summary>
    /// <remarks>A binding follows the account linked to the person at <see cref="PersonnelAccountBinding.BoundAt"/>.
    /// It stays available while that account remains linked and has no effective suspension since then;
    /// readmission and links to other accounts never restore it. Relinking during continuous
    /// unavailability therefore keeps the original start, while relinking the bound account before any
    /// suspension ends the episode. Bindings that are currently available are omitted. This history
    /// read does not establish authority.</remarks>
    Task<
        IReadOnlyDictionary<PersonnelAccountBinding, DateTimeOffset>
    > ListAccountAvailabilityLossesAsync(
        IReadOnlyCollection<PersonnelAccountBinding> bindings,
        CancellationToken cancellationToken
    );
}

/// <summary>A consumer's binding to the account that was linked to a person when it was confirmed.</summary>
/// <param name="PersonId">The bound person.</param>
/// <param name="BoundAt">When the consumer took the admission identity from the person's linked account.</param>
public sealed record PersonnelAccountBinding(Guid PersonId, DateTimeOffset BoundAt);
