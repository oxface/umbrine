using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent.Authoring;

/// <summary>Loads scoped tracked authoring state and applies only a reviewed text and level-guidance proposal.</summary>
/// <remarks>Requires content maintenance. Targets never cross requests; the caller owns the Apply transaction and source locks.</remarks>
internal interface IInterviewContentAuthoring
{
    Task<InterviewContentAuthoringTarget> GetTargetAsync(
        string slug,
        CancellationToken cancellationToken
    );

    /// <summary>Preserves kind, selected criterion identities/revisions and Background notes; flushes audit/business state without committing the caller's transaction.</summary>
    /// <summary>Creates one unpublished proposal-backed draft and audit entry in the caller's locked transaction.</summary>
    Task<InterviewContentDetail> CreateDraftFromProposalAsync(
        InterviewContentKind kind,
        InterviewContentProposal proposal,
        string notes,
        Guid batchId,
        CancellationToken cancellationToken
    );

    Task<InterviewContentDetail> ApplyProposalAsync(
        InterviewContentAuthoringTarget target,
        InterviewContentProposal proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

internal sealed record InterviewContentAuthoringTarget(
    InterviewContentItem Item,
    InterviewContentRevisionRow? CurrentDraft
);
