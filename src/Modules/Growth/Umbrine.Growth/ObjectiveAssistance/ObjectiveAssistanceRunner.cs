using System.Text.Json;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveAssistance;

/// <summary>Adapts the retained domain graph to Growth's shared native execution runtime.</summary>
internal sealed class ObjectiveAssistanceRunner(GrowthDraftRuntime runtime)
{
    private static readonly GrowthDraftDefinition<
        ObjectiveAssistanceInput,
        ObjectiveAssistanceReview,
        ObjectiveAssistanceResponse,
        ObjectiveAssistanceOutcome
    > Definition = new(
        ObjectiveAssistanceWorkflow.Version,
        "growth-objective",
        ObjectiveAssistanceWorkflow.Build,
        (action, input) =>
            new(
                action switch
                {
                    GrowthDraftAction.Adopt => ObjectiveAssistanceDecision.Apply,
                    GrowthDraftAction.Refine => ObjectiveAssistanceDecision.Refine,
                    GrowthDraftAction.Discard => ObjectiveAssistanceDecision.Discard,
                    _ => throw new InvalidOperationException("Unknown draft action."),
                },
                input
            ),
        outcome => outcome.Applied,
        () => new ObjectiveAssistanceUnavailableException()
    );

    internal async Task RunAsync(
        ObjectiveAssistanceConversationRow row,
        ObjectiveAssistanceInput? input,
        ObjectiveAssistanceDecision? decision,
        CancellationToken cancellationToken
    )
    {
        GrowthDraftAction? action = decision switch
        {
            null => null,
            ObjectiveAssistanceDecision.Apply => GrowthDraftAction.Adopt,
            ObjectiveAssistanceDecision.Refine => GrowthDraftAction.Refine,
            ObjectiveAssistanceDecision.Discard => GrowthDraftAction.Discard,
            _ => throw new InvalidOperationException("Unknown draft decision."),
        };
        var review = await runtime.RunAsync(row, input, action, Definition, cancellationToken);
        if (review != null)
            row.Proposal = ObjectiveAssistanceProposalData.From(review.Proposal);
    }
}
