using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.Hiring.Contracts.Interviews.Reports;

public sealed record InterviewReportCompletionSummary(
    Guid Id,
    int Revision,
    DateTimeOffset CompletedAt
);

/// <summary>An author-only publication snapshot, including private preparation; shared readers use IInterviewPublishedReports.</summary>
public sealed record InterviewReportCompletionDetail(
    Guid Id,
    int Revision,
    DateTimeOffset CompletedAt,
    Guid AuthorId,
    string CandidateName,
    string OpeningName,
    InterviewReportContent Content,
    InterviewOverallRating OverallRating,
    string ImpressionComment,
    IReadOnlyList<InterviewCriterion> Criteria,
    IReadOnlyList<InterviewReportSource> Sources,
    InterviewMethodContext Methods,
    string SourceVersion
);

/// <summary>The supplied source version explicitly acknowledges the current selected evidence and methods.</summary>
public sealed record CompleteInterviewReport(long ExpectedVersion, string ReviewedSourceVersion);

public sealed record StartInterviewReportRevision(long ExpectedVersion);

/// <summary>Completes and revises only the current author's assessment after rechecking session access.</summary>
/// <remarks>Completion freezes a separate version and publishes its adopted content to admitted interview participants without progressing a candidate.
/// Starting a revision copies the current completed content into an editable draft; earlier completions remain immutable.
/// Each mutation commits its own transaction with private audit. Preparation reads cannot select another author; shared results use IInterviewPublishedReports.</remarks>
public interface IInterviewReportCompletions
{
    Task<InterviewReportDetail> CompleteAsync(
        string interviewSlug,
        CompleteInterviewReport request,
        CancellationToken cancellationToken
    );
    Task<InterviewReportDetail> StartRevisionAsync(
        string interviewSlug,
        StartInterviewReportRevision request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<InterviewReportCompletionSummary>> ListAsync(
        string interviewSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
    Task<InterviewReportCompletionDetail> GetAsync(
        string interviewSlug,
        Guid completionId,
        CancellationToken cancellationToken
    );
}

public sealed class InterviewReportCompletionNotFoundException : Exception;
