using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public static class PersonnelPermissions
{
    public const string View = "personnel.people.view";
    public const string Manage = "personnel.people.manage";
    public const string AssignHr = "personnel.people.assign-hr";
    public const string LinkAccounts = "personnel.people.link-accounts";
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
    PersonAccountLink? LinkedAccount,
    IReadOnlyList<PersonResponsibleHr> ResponsibleHr,
    long Version
);

public sealed record PersonAccountLink(Guid UserId, string? DisplayName, bool IsActive);

public sealed record PersonCandidateRole(Guid Id, string Name);

[JsonConverter(typeof(JsonStringEnumConverter<PersonCandidateRelationship>))]
public enum PersonCandidateRelationship
{
    [JsonStringEnumMemberName("your-responsible-hr")]
    YourResponsibleHr,

    [JsonStringEnumMemberName("shared-hr-responsibility")]
    SharedHrResponsibility,

    [JsonStringEnumMemberName("you-support-as-hr")]
    YouSupportAsHr,
}

public sealed record PersonCandidate(
    Guid UserId,
    string DisplayName,
    IReadOnlyList<PersonCandidateRole> Roles,
    IReadOnlyList<PersonCandidateRelationship> Relationships,
    bool IsSuggested
);

public sealed record LinkPersonAccount(Guid UserId, long ExpectedVersion);

public sealed record UnlinkPersonAccount(string Reason, long ExpectedVersion);

public sealed record PersonResponsibleHr(Guid UserId, string? DisplayName, bool IsActive);

public sealed record ChangeResponsibleHr(Guid UserId, bool IsAssigned, long ExpectedVersion);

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
[JsonDerivedType(typeof(PersonAccountLinkedV1), "person.account-linked.v1")]
[JsonDerivedType(typeof(PersonAccountUnlinkedV1), "person.account-unlinked.v1")]
[JsonDerivedType(typeof(PersonResponsibleHrChangedV1), "person.responsible-hr-changed.v1")]
[JsonDerivedType(typeof(UnknownPersonHistory), "unknown")]
public abstract record PersonHistoryDetails;

public sealed record PersonCreatedV1(long Version, PersonProfile Draft) : PersonHistoryDetails;

public sealed record PersonDraftSavedV1(long Version, PersonProfile Draft) : PersonHistoryDetails;

public sealed record PersonProfileAppliedV1(long Version, PersonProfile Profile)
    : PersonHistoryDetails;

public sealed record PersonAccountLinkedV1(long Version, Guid UserId, string DisplayName)
    : PersonHistoryDetails;

public sealed record PersonAccountUnlinkedV1(
    long Version,
    Guid UserId,
    string? DisplayName,
    string Reason
) : PersonHistoryDetails;

public sealed record PersonResponsibleHrChangedV1(
    long Version,
    Guid UserId,
    string? DisplayName,
    bool IsAssigned
) : PersonHistoryDetails;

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
    Task<IReadOnlyList<PersonCandidate>> AccountCandidatesAsync(
        CancellationToken cancellationToken
    );
    Task<PersonDetail> LinkAccountAsync(
        string slug,
        LinkPersonAccount request,
        CancellationToken cancellationToken
    );
    Task<PersonDetail> UnlinkAccountAsync(
        string slug,
        UnlinkPersonAccount request,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<PersonCandidate>> ResponsibleHrCandidatesAsync(
        CancellationToken cancellationToken
    );
    Task<PersonDetail> ChangeResponsibleHrAsync(
        string slug,
        ChangeResponsibleHr request,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<PersonHistoryEntry>> HistoryAsync(
        string slug,
        CancellationToken cancellationToken
    );
}

public sealed class PersonNotFoundException : Exception;

public sealed class PersonnelConflictException : Exception;

public sealed class PersonAccountConflictException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class PersonnelValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
