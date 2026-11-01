using Microsoft.Agents.AI.Workflows;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings.Authoring;

internal static partial class OpeningAuthoringWorkflow
{
    [SendsMessage(typeof(OpeningDraftInput))]
    [SendsMessage(typeof(OpeningReviewRequest))]
    [YieldsOutput(typeof(OpeningAuthoringOutcome))]
    private sealed class ReviewDecision() : Executor<OpeningReviewResponse>("opening-decision")
    {
        public override async ValueTask HandleAsync(
            OpeningReviewResponse response,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var proposal =
                await context.ReadStateAsync<OpeningProposal>(
                    "proposal",
                    StateScope,
                    cancellationToken
                ) ?? throw new InvalidOperationException("No proposal is awaiting review.");
            switch (response.Decision)
            {
                case OpeningReviewDecision.Accept:
                    await context.YieldOutputAsync(
                        new OpeningAuthoringOutcome(true),
                        cancellationToken
                    );
                    await context.SendMessageAsync(
                        new OpeningReviewRequest(proposal),
                        cancellationToken: cancellationToken
                    );
                    break;
                case OpeningReviewDecision.Discard:
                    await context.YieldOutputAsync(
                        new OpeningAuthoringOutcome(false),
                        cancellationToken
                    );
                    break;
                case OpeningReviewDecision.Refine:
                    var input =
                        response.Input
                        ?? throw new ArgumentException("Refinement input is required.");
                    await context.SendMessageAsync(input, cancellationToken: cancellationToken);
                    break;
                default:
                    throw new ArgumentException("Unknown review decision.");
            }
        }
    }
}
