using System.Text.Json.Serialization;

namespace Umbrine.Hiring.Contracts.Criteria;

public sealed record RatingScaleLevel(string Key, string Label);

public sealed record RubricLevelDraft(string Key, string Label, string Description);

public sealed record CriterionDraft(
    string Name,
    string Description,
    IReadOnlyList<RubricLevelDraft> Levels
)
{
    private readonly List<RubricLevelDraft> levels = Levels is null ? null! : Levels.ToList();

    private CriterionDraft()
        : this("", "", []) { }

    /// <summary>A read-only snapshot; caller-owned collections cannot change this value.</summary>
    public IReadOnlyList<RubricLevelDraft> Levels
    {
        get => levels?.AsReadOnly()!;
        init => levels = value is null ? null! : value.ToList();
    }
}

public sealed record CriterionDraftInput(
    string Notes,
    CriterionDraft? CurrentDraft,
    string Feedback,
    IReadOnlyList<RatingScaleLevel>? RatingScale = null,
    [property: JsonConverter(typeof(JsonStringEnumConverter<CriterionProposalScope>))]
        CriterionProposalScope Scope = CriterionProposalScope.WholeCriterion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? PlannerGuidance = null
);

public sealed record CriterionReviewRequest(CriterionDraft Proposal);
