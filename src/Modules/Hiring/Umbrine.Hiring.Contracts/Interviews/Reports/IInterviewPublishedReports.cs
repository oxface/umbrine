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
/// <remarks>Each publication is immediately visible, even before the reader publishes their own assessment.
/// Later working revisions remain private. Revoked session access removes access to published versions too.
/// These reads never expose preparation, draft history or assistant conversations.</remarks>
public interface IInterviewPublishedReports
{
    Task<PagedResult<InterviewPublishedReportSummary>> ListAsync(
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
