using Microsoft.Agents.AI.Workflows;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

internal static partial class OpeningTypeAuthoringWorkflow
{
    // This feature keeps its conversation open after Apply; closing authoring graphs omit this edge.
    [SendsMessage(typeof(OpeningTypeReviewRequest))]
    private sealed class ContinueReview()
        : Executor<AuthoringReviewOutcome<OpeningTypeProposal>>("openingtypes-continue-review")
    {
        public override async ValueTask HandleAsync(
            AuthoringReviewOutcome<OpeningTypeProposal> outcome,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            if (outcome.Accepted)
                await context.SendMessageAsync(
                    new OpeningTypeReviewRequest(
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
