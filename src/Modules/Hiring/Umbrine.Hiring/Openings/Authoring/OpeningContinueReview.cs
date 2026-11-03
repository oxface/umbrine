using Microsoft.Agents.AI.Workflows;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings.Authoring;

internal static partial class OpeningAuthoringWorkflow
{
    // This feature keeps its conversation open after Apply; closing authoring graphs omit this edge.
    [SendsMessage(typeof(OpeningReviewRequest))]
    private sealed class ContinueReview()
        : Executor<AuthoringReviewOutcome<OpeningProposal>>("openings-continue-review")
    {
        public override async ValueTask HandleAsync(
            AuthoringReviewOutcome<OpeningProposal> outcome,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            if (outcome.Accepted)
                await context.SendMessageAsync(
                    new OpeningReviewRequest(
                        outcome.Proposal
                            ?? throw new InvalidOperationException(
                                "No applied proposal is available."
                            )
                    ),
                    cancellationToken: cancellationToken
                );
        }
    }
}
