using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectReviewIssue>))]
public enum ProjectReviewIssue
{
    All = 1,
    Pending = 2,
    MissingReviewer = 3,
}

public sealed record ProjectReviewOversight(
    DateTimeOffset AsOf,
    int PendingEntries,
    int ProjectsWithPendingEntries,
    int ProjectsWithoutReviewer,
    PagedResult<ProjectReviewExceptionRow> Projects
);

public sealed record ProjectReviewExceptionRow(
    Guid ProjectId,
    string ProjectName,
    string? PrimaryReviewer,
    string? SubstituteReviewer,
    int PendingEntries,
    DateTimeOffset? OldestSubmittedAt
)
{
    public bool MissingReviewer => PrimaryReviewer is null && SubstituteReviewer is null;
}
