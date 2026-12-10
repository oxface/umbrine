using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public static class PersonnelPermissions
{
    public const string View = "personnel.people.view";
    public const string Manage = "personnel.people.manage";

    // Existing grants retain their persisted permission key.
    public const string AssignJobProfile = "personnel.people.assign-role-profile";
    public const string AssignHr = "personnel.people.assign-hr";
    public const string LinkAccounts = "personnel.people.link-accounts";
    public const string ManageReportingLines = "personnel.people.manage-reporting-lines";
    public const string ManageAffiliations = "personnel.people.manage-affiliations";
}

public sealed record PersonHistoricalSkillBaseline(
    string SourceName,
    DateOnly AssessedOn,
    string OriginalRating,
    string ConfirmedBy
);

public sealed record PersonSkillLevel(
    string SkillSlug,
    string SkillName,
    int Revision,
    string? LevelKey,
    string? LevelLabel,
    bool IsWithdrawn,
    DateTimeOffset ConfirmedAt,
    Guid? ReviewId,
    PersonHistoricalSkillBaseline? HistoricalBaseline = null
);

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

/// <summary>Provides contextual relationship hints about a candidate, derived for the response and not stored.</summary>
/// <remarks>These hints do not indicate whether the member is eligible or suggested.</remarks>
[JsonConverter(typeof(JsonStringEnumConverter<PersonCandidateRelationship>))]
public enum PersonCandidateRelationship
{
    [JsonStringEnumMemberName("your-responsible-hr")]
    YourResponsibleHr = 1,

    [JsonStringEnumMemberName("shared-hr-responsibility")]
    SharedHrResponsibility = 2,

    [JsonStringEnumMemberName("you-support-as-hr")]
    YouSupportAsHr = 3,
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
[JsonDerivedType(typeof(PersonProfileImportedV1), "person.profile-imported.v1")]
[JsonDerivedType(typeof(PersonAffiliationImportedV1), "person.affiliation-imported.v1")]
[JsonDerivedType(typeof(PersonManagerImportedV1), "person.manager-imported.v1")]
[JsonDerivedType(typeof(PersonAccountLinkedV1), "person.account-linked.v1")]
[JsonDerivedType(typeof(PersonAccountUnlinkedV1), "person.account-unlinked.v1")]
[JsonDerivedType(typeof(PersonResponsibleHrChangedV1), "person.responsible-hr-changed.v1")]
[JsonDerivedType(typeof(PersonJobProfileAssignmentChangedV1), "person.role-assignment-changed.v1")]
[JsonDerivedType(typeof(EmploymentRecordedV1), "employment.confirmed-hire-recorded.v1")]
[JsonDerivedType(typeof(ExistingEmploymentRecordedV1), "employment.existing-recorded.v1")]
[JsonDerivedType(typeof(EmploymentCorrectionProposedV1), "employment.correction-proposed.v1")]
[JsonDerivedType(typeof(EmploymentCorrectionAppliedV1), "employment.correction-applied.v1")]
[JsonDerivedType(typeof(EmploymentCorrectionWithdrawnV1), "employment.correction-withdrawn.v1")]
[JsonDerivedType(typeof(EmploymentEndRecordedV1), "employment.end-recorded.v1")]
[JsonDerivedType(typeof(EmploymentDateChangedV1), "employment.date-changed.v1")]
[JsonDerivedType(typeof(PersonReportingLineChangedV1), "person.reporting-line-changed.v1")]
[JsonDerivedType(typeof(PersonAffiliationChangedV1), "person.affiliation-changed.v1")]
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

public sealed record PersonJobProfileAssignmentChangedV1(
    long Version,
    PersonJobProfileAssignment Assignment,
    string Reason
) : PersonHistoryDetails;

public sealed record UnknownPersonHistory : PersonHistoryDetails;

/// <summary>Manages organization-scoped personnel records independently of application accounts.</summary>
/// <remarks>Reads require personnel viewing authority, including its manage permission. Writes enforce their specific business permission and retain audit history.</remarks>
public interface IPeople
{
    /// <summary>Lists personnel in the current organization, including drafts.</summary>
    Task<IReadOnlyList<PersonSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Reads approved skill standing and minimal provenance after professional-profile authorization; private review feedback is excluded.</summary>
    Task<IReadOnlyList<PersonSkillLevel>> SkillLevelsAsync(
        string slug,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an unapplied profile draft without requiring an application account.</summary>
    Task<PersonDetail> CreateAsync(PersonProfile draft, CancellationToken cancellationToken);

    /// <summary>Loads a personnel record by slug, or throws when it is unavailable in this organization.</summary>
    Task<PersonDetail> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Saves editable profile data without replacing the recorded profile; rejects a stale version.</summary>
    Task<PersonDetail> SaveDraftAsync(
        string slug,
        SavePersonDraft draft,
        CancellationToken cancellationToken
    );

    /// <summary>Validates and records the current profile draft; rejects a stale version.</summary>
    Task<PersonDetail> ApplyAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Lists active organization members available for account linking, with role and relationship hints.</summary>
    /// <remarks>Requires account-linking authority. Candidate hints do not grant permission to link a record.</remarks>
    Task<IReadOnlyList<PersonCandidate>> AccountCandidatesAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Explicitly binds a personnel record to an active organization member, rejecting stale or conflicting bindings.</summary>
    Task<PersonDetail> LinkAccountAsync(
        string slug,
        LinkPersonAccount request,
        CancellationToken cancellationToken
    );

    /// <summary>Removes the application-account binding and audits the supplied reason without deleting the personnel record.</summary>
    Task<PersonDetail> UnlinkAccountAsync(
        string slug,
        UnlinkPersonAccount request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists active member candidates for People Partner responsibility, prioritizing relevant permissions and relationships.</summary>
    /// <remarks>Requires responsibility-assignment authority. Role names are hints rather than authorization checks.</remarks>
    Task<IReadOnlyList<PersonCandidate>> ResponsibleHrCandidatesAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Assigns or removes a responsible People Partner independently of role membership; rejects a stale version.</summary>
    Task<PersonDetail> ChangeResponsibleHrAsync(
        string slug,
        ChangeResponsibleHr request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the personnel record's complete visible audit history in the current organization.</summary>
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

public sealed record EmploymentRecordedV1(Guid PeriodId, Guid SourceId, DateOnly StartOn)
    : PersonHistoryDetails;
