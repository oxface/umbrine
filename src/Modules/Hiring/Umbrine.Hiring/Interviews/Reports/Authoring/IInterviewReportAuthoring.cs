using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Interviews.Reports.Authoring;

/// <summary>Authorized current-author target and adoption seam; the caller owns the transaction and source locks.</summary>
internal interface IInterviewReportAuthoring
{
    Task<InterviewReportTarget> GetTargetAsync(
        string interviewSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Flushes the private report and audit without committing the caller's transaction.</summary>
    Task<InterviewReportDetail> ApplyProposalAsync(
        InterviewReportTarget target,
        InterviewReportContent proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

internal sealed record InterviewReportTarget(InterviewSession Session, InterviewReportDetail Detail)
{
    internal void EnsureDraft()
    {
        if (Detail.State != InterviewReportState.Draft)
            throw new HiringValidationException("hiring.report.completed");
    }

    internal Guid SessionId => Session.Id;
    internal long Version => Detail.Version;
    internal string SourceVersion => Detail.SourceVersion;
    internal InterviewReportContent Content => Detail.Content;
}
