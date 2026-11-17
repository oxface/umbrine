using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.PerformanceReviews.Assistance;

internal sealed record ReviewDraftRequest(ReviewDraftProposal Proposal);

internal enum ReviewDraftDecision
{
    Adopt = 1,
    Refine = 2,
    Discard = 3,
}

internal sealed record ReviewDraftResponse(
    ReviewDraftDecision Decision,
    ReviewDraftInput? Input = null
);

internal sealed record ReviewDraftOutcome(bool Adopted);

internal static class ReviewDraftWorkflow
{
    internal const string Version = "growth-performance-review-v2";

    internal static Workflow Build(IChatClient client, string model, ChatHistoryProvider history) =>
        ReviewedAgentWorkflow.Build<
            ReviewDraftInput,
            ReviewDraftProposal,
            ReviewDraftRequest,
            ReviewDraftResponse
        >(
            Version,
            ReviewDraftAgent.Create(client, model, history),
            ReviewDraftAgent.Message,
            ReviewDraftAgent.Read,
            proposal => new(proposal),
            new Decision()
        );

    private sealed class Decision() : Executor<ReviewDraftResponse>("draft-decision")
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder builder) =>
            base.ConfigureProtocol(builder)
                .SendsMessage<ReviewDraftInput>()
                .YieldsOutput<ReviewDraftOutcome>();

        public override async ValueTask HandleAsync(
            ReviewDraftResponse response,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            if (response.Decision == ReviewDraftDecision.Refine)
                await context.SendMessageAsync(
                    response.Input
                        ?? throw new InvalidOperationException("Refinement input required."),
                    cancellationToken: cancellationToken
                );
            else if (response.Decision is ReviewDraftDecision.Adopt or ReviewDraftDecision.Discard)
                await context.YieldOutputAsync(
                    new ReviewDraftOutcome(response.Decision == ReviewDraftDecision.Adopt),
                    cancellationToken
                );
            else
                throw new InvalidOperationException("Unknown draft decision.");
        }
    }
}
