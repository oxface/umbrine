using System.Text.Json.Serialization;

namespace Umbrine.Hiring.Contracts.Criteria;

public sealed record RatingScaleLevel(string Key, string Label);

public sealed record RubricLevelDraft(string Key, string Label, string Description);

public sealed record CriterionDraft(
    string Name,
    string Description,
    IReadOnlyList<RubricLevelDraft> Levels
);

public sealed record CriterionDraftInput(
    string Notes,
    CriterionDraft? CurrentDraft,
    string Feedback,
    IReadOnlyList<RatingScaleLevel>? RatingScale = null,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CriterionProposalScope>))]
        CriterionProposalScope Scope = CriterionProposalScope.WholeCriterion
);

public enum CriterionReviewDecision
{
    Accept = 1,
    Refine = 2,
    Discard = 3,
}

public sealed record CriterionReviewRequest(CriterionDraft Proposal);

public sealed record CriterionReviewResponse(
    CriterionReviewDecision Decision,
    string Feedback = "",
    CriterionDraft? CurrentDraft = null,
    string? CurrentNotes = null,
    CriterionProposalScope? Scope = null
);

// An accepted proposal still requires the caller's concurrency, permission and save checks.
public sealed record CriterionAuthoringOutcome(bool Accepted, CriterionDraft? Proposal);
