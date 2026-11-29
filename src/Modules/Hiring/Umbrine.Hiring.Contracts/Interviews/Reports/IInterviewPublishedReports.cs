using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Interviews.Reports;

public sealed record InterviewPublishedReportSummary(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    int Revision,
    DateTimeOffset CompletedAt,
    InterviewOverallRating OverallRating
);

public sealed record InterviewPublishedReportPage(
    IReadOnlyList<InterviewPublishedReportSummary> Items,
    int PageIndex,
    int PageSize,
    int TotalCount,
    InterviewPeerReportAvailability PeerAvailability
);

[JsonConverter(typeof(JsonStringEnumConverter<InterviewPeerReportAvailability>))]
public enum InterviewPeerReportAvailability
{
    Available = 1,
    AwaitingRequiredAssessments = 2,
    OwnReportsOnly = 3,
}

/// <summary>Only adopted assessment content. Private preparation, source identifiers and methods are excluded.</summary>
public sealed record InterviewPublishedReportDetail(
    Guid Id,
    int Revision,
    DateTimeOffset CompletedAt,
    Guid AuthorId,
    string AuthorName,
    string CandidateName,
    string OpeningName,
    InterviewReportContent Content,
    InterviewOverallRating OverallRating,
    IReadOnlyList<InterviewCriterion> Criteria
);

/// <summary>Reads immutable published assessments for currently admitted interview participants.</summary>
/// <remarks>Standalone publications are immediately visible. Stage peers receive results when every required
/// report has been published. Working revisions stay private and revocation removes access to publications.</remarks>
public interface IInterviewPublishedReports
{
    Task<InterviewPublishedReportPage> ListAsync(
        string interviewSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
    Task<InterviewPublishedReportDetail> GetAsync(
        string interviewSlug,
        Guid completionId,
        CancellationToken cancellationToken
    );
}
