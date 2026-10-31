using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>Provides tracked criterion state and proposal adoption inside the Hiring module.</summary>
/// <remarks>Requires criterion maintenance authority. Tracked targets belong to the current scoped unit of work and must not cross requests.</remarks>
internal interface ICriterionAuthoring
{
    /// <summary>Loads the criterion and optional current draft, or throws when the criterion is unavailable in this organization.</summary>
    Task<CriterionAuthoringTarget> GetTargetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Applies a proposal to the existing draft and stages revision history with its source conversation.</summary>
    /// <remarks>The caller owns an open transaction. This operation flushes tracked changes but never commits that transaction.</remarks>
    Task<CriterionDetail> ApplyProposalAsync(
        CriterionAuthoringTarget target,
        CriterionDraft proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

/// <summary>A tracked aggregate and its optional current draft, scoped to one authoring operation.</summary>
internal sealed record CriterionAuthoringTarget(
    AssessmentCriterion Criterion,
    CriterionRevisionRow? CurrentDraft
);
