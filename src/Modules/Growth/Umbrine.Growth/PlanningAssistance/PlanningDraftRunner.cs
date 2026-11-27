using System.Text.Json;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PlanningAssistance;

/// <summary>Adapts the retained domain graph to Growth's shared native execution runtime.</summary>
internal sealed class PlanningDraftRunner(GrowthDraftRuntime runtime)
{
    private static readonly GrowthDraftDefinition<
        PlanningDraftInput,
        PlanningDraftRequest,
        PlanningDraftResponse,
        PlanningDraftOutcome
    > Definition = new(
        PlanningDraftWorkflow.Version,
        "growth-planning",
        PlanningDraftWorkflow.Build,
        (action, input) =>
            new(
                action switch
                {
                    GrowthDraftAction.Adopt => PlanningDraftDecision.Adopt,
                    GrowthDraftAction.Refine => PlanningDraftDecision.Refine,
                    GrowthDraftAction.Discard => PlanningDraftDecision.Discard,
                    _ => throw new InvalidOperationException("Unknown draft action."),
                },
                input
            ),
        outcome => outcome.Adopted,
        () => new GrowthPlanningAssistanceUnavailableException()
    );

    private static readonly GrowthDraftDefinition<
        PlanningDraftInput,
        PlanningDraftRequest,
        PlanningDraftResponse,
        PlanningDraftOutcome
    > JobProfileDefinition = Definition with
    {
        Version = PlanningDraftWorkflow.JobProfileVersion,
        HistoryScope = "growth-job-profile",
        Build = PlanningDraftWorkflow.BuildJobProfile,
    };

    private static readonly GrowthDraftDefinition<
        PlanningDraftInput,
        PlanningDraftRequest,
        PlanningDraftResponse,
        PlanningDraftOutcome
    > SkillTagsDefinition = Definition with
    {
        Version = PlanningDraftWorkflow.SkillTagsVersion,
        HistoryScope = "growth-skill-tags",
        Build = PlanningDraftWorkflow.BuildSkillTags,
    };

    internal async Task RunAsync(
        PlanningDraftConversationRow row,
        PlanningDraftInput? input,
        PlanningDraftDecision? decision,
        CancellationToken cancellationToken
    )
    {
        GrowthDraftAction? action = decision switch
        {
            null => null,
            PlanningDraftDecision.Adopt => GrowthDraftAction.Adopt,
            PlanningDraftDecision.Refine => GrowthDraftAction.Refine,
            PlanningDraftDecision.Discard => GrowthDraftAction.Discard,
            _ => throw new InvalidOperationException("Unknown draft decision."),
        };
        var definition = row.Kind switch
        {
            GrowthDraftKind.JobProfile => JobProfileDefinition,
            GrowthDraftKind.SkillTags => SkillTagsDefinition,
            _ => Definition,
        };
        var review = await runtime.RunAsync(row, input, action, definition, cancellationToken);
        if (review != null)
            row.Proposal = JsonSerializer.SerializeToDocument(review.Proposal);
    }
}
