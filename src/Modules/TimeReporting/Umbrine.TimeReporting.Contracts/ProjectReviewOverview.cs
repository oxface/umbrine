using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectReviewOverviewFilter>))]
public enum ProjectReviewOverviewFilter
{
    All = 1,
    NeedsAttention = 2,
    AwaitingApproval = 3,
    AwaitingResubmission = 4,
    MissingReviewer = 5,
    NoSubmissions = 6,
    Reviewed = 7,
}

public sealed record ReportingReviewer(Guid PersonId, string Name);

public sealed record ProjectReviewOverviewRow(
    Guid ProjectId,
    string ProjectName,
    Guid? CustomerAccountId,
    ReportingReviewer? PrimaryReviewer,
    ReportingReviewer? SubstituteReviewer,
    decimal ApprovedHours,
    int ApprovedAdjustments,
    int PendingEntries,
    decimal PendingHours,
    int ReturnedEntries,
    DateTimeOffset? OldestSubmittedAt
)
{
    public bool MissingReviewer => PrimaryReviewer is null && SubstituteReviewer is null;
    public bool NoSubmissions =>
        ApprovedHours == 0
        && ApprovedAdjustments == 0
        && PendingEntries == 0
        && ReturnedEntries == 0;
    public bool Reviewed =>
        (ApprovedHours > 0 || ApprovedAdjustments > 0)
        && PendingEntries == 0
        && ReturnedEntries == 0;
}

public sealed record AccountProjectReviewRollup(
    Guid? CustomerAccountId,
    string? CustomerAccountName,
    int Projects,
    int ReviewedProjects,
    int PendingEntries,
    int ReturnedEntries
);

public sealed record ProjectReviewOverview(
    DateOnly Today,
    DateOnly StartsOn,
    DateOnly EndsOn,
    DateTimeOffset AsOf,
    PagedResult<ProjectReviewOverviewRow> Projects,
    IReadOnlyList<AccountProjectReviewRollup> Accounts,
    IReadOnlyList<ReportingReviewer> Reviewers,
    ReportingDeadline? Deadline
);
