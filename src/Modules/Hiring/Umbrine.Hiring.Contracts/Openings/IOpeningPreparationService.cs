using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Openings;

[JsonConverter(typeof(JsonStringEnumConverter<OpeningPreparationStatus>))]
public enum OpeningPreparationStatus
{
    NotReviewed = 1,
    Reviewed = 2,
    ChangedSinceReview = 3,
}

public sealed record OpeningTeamPerson(
    Guid PersonId,
    string PersonSlug,
    string DisplayName,
    bool IsAvailable,
    bool HasAccount
);

public sealed record OpeningPreparationReview(
    Guid ReviewerPersonId,
    Guid ReviewerUserId,
    string ReviewerName,
    DateTimeOffset ReviewedAt,
    string Comment
);

public sealed record OpeningPreparationDetail(
    long Version,
    long OpeningVersion,
    string SourceVersion,
    string CurrentFingerprint,
    OpeningPreparationStatus Status,
    OpeningTeamPerson? Coordinator,
    OpeningTeamPerson? Reviewer,
    OpeningPreparationReview? LastReview,
    bool CanReview
);

public sealed record SaveOpeningTeam(
    long ExpectedVersion,
    Guid? CoordinatorPersonId,
    Guid? ReviewerPersonId
);

public sealed record RecordOpeningPreparationReview(
    long ExpectedVersion,
    long ExpectedOpeningVersion,
    string ExpectedSourceVersion,
    string ExpectedFingerprint,
    string Comment
);

/// <summary>Coordinates an Opening's personnel responsibilities and advisory assessment-preparation review.</summary>
/// <remarks>Reads require Opening and referenced source viewing. Team changes require Opening maintenance.
/// Review requires its distinct business permission and the assigned reviewer's active linked account.
/// Assignment grants no permissions. Mutations own their transaction, optimistic checks and audit;
/// review locks the Opening and its sources and retains the exact reviewed basis in history.
/// Review is advisory and never changes Opening authoring versions or blocks interviewing.</remarks>
public interface IOpeningPreparationService
{
    Task<OpeningPreparationDetail> GetAsync(
        string openingSlug,
        CancellationToken cancellationToken
    );
    Task<PagedResult<OpeningTeamPerson>> ListPeopleAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );
    Task<OpeningPreparationDetail> SaveTeamAsync(
        string openingSlug,
        SaveOpeningTeam request,
        CancellationToken cancellationToken
    );
    Task<OpeningPreparationDetail> RecordReviewAsync(
        string openingSlug,
        RecordOpeningPreparationReview request,
        CancellationToken cancellationToken
    );
}
