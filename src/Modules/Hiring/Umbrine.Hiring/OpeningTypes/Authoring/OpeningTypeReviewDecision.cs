using Microsoft.Agents.AI.Workflows;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

internal static partial class OpeningTypeAuthoringWorkflow
{
    [SendsMessage(typeof(OpeningTypeDraftInput))]
    [SendsMessage(typeof(OpeningTypeReviewRequest))]
    [YieldsOutput(typeof(OpeningTypeAuthoringOutcome))]
    private sealed class ReviewDecision()
        : Executor<OpeningTypeReviewResponse>("opening-type-decision")
    {
        public override async ValueTask HandleAsync(
            OpeningTypeReviewResponse response,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var proposal =
                await context.ReadStateAsync<OpeningTypeProposal>(
                    "proposal",
                    StateScope,
                    cancellationToken
                ) ?? throw new InvalidOperationException("No proposal is awaiting review.");
            switch (response.Decision)
            {
                case OpeningTypeReviewDecision.Accept:
                    await context.YieldOutputAsync(
                        new OpeningTypeAuthoringOutcome(true),
                        cancellationToken
                    );
                    await context.SendMessageAsync(
                        new OpeningTypeReviewRequest(proposal),
                        cancellationToken: cancellationToken
                    );
                    break;
                case OpeningTypeReviewDecision.Discard:
                    await context.YieldOutputAsync(
                        new OpeningTypeAuthoringOutcome(false),
                        cancellationToken
                    );
                    break;
                case OpeningTypeReviewDecision.Refine:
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
