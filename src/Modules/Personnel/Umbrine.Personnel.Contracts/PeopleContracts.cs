using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public static class PersonnelPermissions
{
    public const string View = "personnel.people.view";
    public const string Manage = "personnel.people.manage";
}

public sealed record PersonProfile(string DisplayName, string? ContactEmail);

public sealed record PersonSummary(
    Guid Id,
    string Slug,
    string DisplayName,
    string Status,
    bool HasUnappliedChanges,
    long Version
);

public sealed record PersonDetail(
    Guid Id,
    string Slug,
    PersonProfile Draft,
    PersonProfile? Recorded,
    long Version
);

public sealed record SavePersonDraft(PersonProfile Profile, long ExpectedVersion);

public sealed record ApplyPersonProfile(long ExpectedVersion);

public sealed record PersonHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    PersonHistoryDetails Details
);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PersonCreatedV1), "person.created.v1")]
[JsonDerivedType(typeof(PersonDraftSavedV1), "person.draft-saved.v1")]
[JsonDerivedType(typeof(PersonProfileAppliedV1), "person.profile-applied.v1")]
[JsonDerivedType(typeof(UnknownPersonHistory), "unknown")]
public abstract record PersonHistoryDetails;

public sealed record PersonCreatedV1(long Version, PersonProfile Draft) : PersonHistoryDetails;

public sealed record PersonDraftSavedV1(long Version, PersonProfile Draft) : PersonHistoryDetails;

public sealed record PersonProfileAppliedV1(long Version, PersonProfile Profile)
    : PersonHistoryDetails;

public sealed record UnknownPersonHistory : PersonHistoryDetails;

public interface IPeople
{
    Task<IReadOnlyList<PersonSummary>> ListAsync(CancellationToken cancellationToken);
    Task<PersonDetail> CreateAsync(PersonProfile draft, CancellationToken cancellationToken);
    Task<PersonDetail> GetAsync(string slug, CancellationToken cancellationToken);
    Task<PersonDetail> SaveDraftAsync(
        string slug,
        SavePersonDraft draft,
        CancellationToken cancellationToken
    );
    Task<PersonDetail> ApplyAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<PersonHistoryEntry>> HistoryAsync(
        string slug,
        CancellationToken cancellationToken
    );
}

public sealed class PersonNotFoundException : Exception;

public sealed class PersonnelConflictException : Exception;

public sealed class PersonnelValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
