using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<PersonAffiliationKind>))]
public enum PersonAffiliationKind
{
    Unit = 1,
    Location = 2,
}

public sealed record PersonAffiliationDefinition(
    Guid Id,
    string Name,
    PersonAffiliationKind Kind,
    string? ParentPath,
    bool IsArchived,
    bool IsBusinessUnit
);

public sealed record PersonAffiliationPeriod(
    Guid Id,
    Guid DefinitionId,
    PersonAffiliationKind Kind,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    DateTimeOffset? CancelledAt
);

public sealed record PersonAffiliationWorkspace(
    long Version,
    DateOnly Today,
    IReadOnlyList<PersonAffiliationDefinition> Definitions,
    IReadOnlyList<PersonAffiliationPeriod> Periods
);

public sealed record RecordPersonAffiliation(
    Guid DefinitionId,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    long ExpectedVersion
);

public sealed record EndPersonAffiliation(DateOnly EndsOn, long ExpectedVersion);

public sealed record CancelPersonAffiliation(long ExpectedVersion);

public sealed record PersonAffiliationChangedV1(
    string DefinitionName,
    PersonAffiliationPeriod? Before,
    PersonAffiliationPeriod After,
    PersonAffiliationPeriod? RelatedBefore,
    PersonAffiliationPeriod? RelatedAfter
) : PersonHistoryDetails;

/// <summary>Reads and maintains dated unit and location affiliations for a Personnel record.</summary>
public interface IPersonAffiliations
{
    Task<PersonAffiliationWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    Task<PersonAffiliationWorkspace> RecordAsync(
        string personSlug,
        RecordPersonAffiliation request,
        CancellationToken cancellationToken
    );

    Task<PersonAffiliationWorkspace> EndAsync(
        string personSlug,
        Guid periodId,
        EndPersonAffiliation request,
        CancellationToken cancellationToken
    );

    Task<PersonAffiliationWorkspace> CancelAsync(
        string personSlug,
        Guid periodId,
        CancelPersonAffiliation request,
        CancellationToken cancellationToken
    );
}
