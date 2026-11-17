using System.Text.Json;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews.Assistance;

/// <summary>Adapts the retained domain graph to Growth's shared native execution runtime.</summary>
internal sealed class ReviewDraftRunner(GrowthDraftRuntime runtime)
{
    private static readonly GrowthDraftDefinition<
        ReviewDraftInput,
        ReviewDraftRequest,
        ReviewDraftResponse,
        ReviewDraftOutcome
    > Definition = new(
        ReviewDraftWorkflow.Version,
        "growth-performance-review",
        ReviewDraftWorkflow.Build,
        (action, input) =>
            new(
                action switch
                {
                    GrowthDraftAction.Adopt => ReviewDraftDecision.Adopt,
                    GrowthDraftAction.Refine => ReviewDraftDecision.Refine,
                    GrowthDraftAction.Discard => ReviewDraftDecision.Discard,
                    _ => throw new InvalidOperationException("Unknown draft action."),
                },
                input
            ),
        outcome => outcome.Adopted,
        () => new PerformanceReviewAssistanceUnavailableException()
    );

    internal async Task RunAsync(
        ReviewDraftConversationRow row,
        ReviewDraftInput? input,
        ReviewDraftDecision? decision,
        CancellationToken cancellationToken
    )
    {
        GrowthDraftAction? action = decision switch
        {
            null => null,
            ReviewDraftDecision.Adopt => GrowthDraftAction.Adopt,
            ReviewDraftDecision.Refine => GrowthDraftAction.Refine,
            ReviewDraftDecision.Discard => GrowthDraftAction.Discard,
            _ => throw new InvalidOperationException("Unknown draft decision."),
        };
        var review = await runtime.RunAsync(row, input, action, Definition, cancellationToken);
        if (review != null)
            row.Proposal = JsonSerializer.SerializeToDocument(review.Proposal);
    }
}
