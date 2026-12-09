using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Server.Testing;

// Fixture transport only: planners and rubric agents receive distinct deterministic responses.
public static class AuthoringFixturePlans
{
    private const string RubricMarker = "Fixture rubric: ";

    public static object OpeningType(OpeningTypeProposal proposal) =>
        new
        {
            proposal.Name,
            proposal.Description,
            Criteria = proposal.Criteria.Select(Selection).ToArray(),
        };

    public static object Opening(OpeningProposal proposal) =>
        new
        {
            proposal.Name,
            proposal.Description,
            proposal.Requirements,
            Scope = proposal.Scope is null
                ? null
                : new
                {
                    proposal.Scope.OpeningType,
                    AdditionalCriteria = proposal
                        .Scope.AdditionalCriteria.Select(x => new
                        {
                            Criterion = Selection(x.Criterion),
                            x.TargetLevelKey,
                            x.Priority,
                            x.AssessmentNotes,
                        })
                        .ToArray(),
                },
        };

    public static ChatResponse? ReadCriterion(CriterionDraftInput input)
    {
        // The planner's drafting instruction travels as PlannerGuidance, never as Feedback.
        var guidance = input.PlannerGuidance;
        var start = guidance?.IndexOf(RubricMarker, StringComparison.Ordinal) ?? -1;
        if (guidance is null || start < 0)
            return null;
        return new(new ChatMessage(ChatRole.Assistant, guidance[(start + RubricMarker.Length)..]))
        {
            FinishReason = ChatFinishReason.Stop,
        };
    }

    private static object Selection(CriterionSuggestion suggestion) =>
        new
        {
            suggestion.Key,
            suggestion.Action,
            suggestion.CriterionName,
            suggestion.Reason,
            suggestion.CriterionSlug,
            suggestion.Revision,
            suggestion.ExpectedVersion,
            suggestion.ChangeIntent,
            DraftingInstruction = suggestion.Action == CriterionSuggestionAction.Reuse
                ? null
                : RubricMarker
                    + JsonSerializer.Serialize(suggestion.Content, JsonSerializerOptions.Web),
        };
}
