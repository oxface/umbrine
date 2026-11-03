namespace Umbrine.Hiring.Contracts.Authoring;

public enum AuthoringReviewDecision
{
    Accept = 1,
    Refine = 2,
    Discard = 3,
}

/// <summary>A human decision; refinement supplies a complete current feature-owned input.</summary>
public sealed record AuthoringReviewResponse<TInput>(
    AuthoringReviewDecision Decision,
    TInput? Input = default
)
    where TInput : class;

/// <summary>A graph outcome, not authorization to persist business content.</summary>
public sealed record AuthoringReviewOutcome<TProposal>(bool Accepted, TProposal? Proposal = default)
    where TProposal : class;
