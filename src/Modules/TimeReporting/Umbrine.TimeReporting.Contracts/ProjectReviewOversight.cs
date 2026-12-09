using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectReviewIssue>))]
public enum ProjectReviewIssue
{
    All = 1,
    Pending = 2,
    MissingReviewer = 3,
    AwaitingReviewerDesignation = 4,
}

public sealed record ProjectReviewOversight(
    DateTimeOffset AsOf,
    int PendingEntries,
    int ProjectsWithPendingEntries,
    int ProjectsWithoutReviewer,
    PagedResult<ProjectReviewExceptionRow> Projects,
    int ProjectsAwaitingReviewerDesignation = 0
);

/// <param name="EntriesAwaitingReviewerDesignation">Submissions from the project's only available
/// reviewer, which nobody else can approve until another reviewer is designated.</param>
public sealed record ProjectReviewExceptionRow(
    Guid ProjectId,
    string ProjectName,
    string? PrimaryReviewer,
    string? SubstituteReviewer,
    int PendingEntries,
    DateTimeOffset? OldestSubmittedAt,
    int EntriesAwaitingReviewerDesignation = 0
)
{
    public bool MissingReviewer => PrimaryReviewer is null && SubstituteReviewer is null;

    public bool AwaitsReviewerDesignation => EntriesAwaitingReviewerDesignation > 0;
}
