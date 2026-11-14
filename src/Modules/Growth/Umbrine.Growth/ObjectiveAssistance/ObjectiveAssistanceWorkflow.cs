using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.ObjectiveAssistance;

internal sealed record ObjectiveAssistanceReview(ObjectiveAssistanceProposal Proposal);

internal enum ObjectiveAssistanceDecision
{
    Apply = 1,
    Refine = 2,
    Discard = 3,
}

internal sealed record ObjectiveAssistanceResponse(
    ObjectiveAssistanceDecision Decision,
    ObjectiveAssistanceInput? Input = null
);

internal sealed record ObjectiveAssistanceOutcome(bool Applied);

internal static class ObjectiveAssistanceWorkflow
{
    internal const string Version = "growth-objective-assistance-v1";

    internal static Workflow Build(IChatClient client, string model, ChatHistoryProvider history) =>
        ReviewedAgentWorkflow.Build<
            ObjectiveAssistanceInput,
            ObjectiveAssistanceProposal,
            ObjectiveAssistanceReview,
            ObjectiveAssistanceResponse
        >(
            Version,
            ObjectiveAssistanceAgent.Create(client, model, history: history),
            ObjectiveAssistanceAgent.CreateMessage,
            ObjectiveAssistanceAgent.ReadProposal,
            proposal => new(proposal),
            new Decision()
        );

    private sealed class Decision() : Executor<ObjectiveAssistanceResponse>("draft-decision")
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder builder) =>
            base.ConfigureProtocol(builder)
                .SendsMessage<ObjectiveAssistanceInput>()
                .YieldsOutput<ObjectiveAssistanceOutcome>();

        public override async ValueTask HandleAsync(
            ObjectiveAssistanceResponse response,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            switch (response.Decision)
            {
                case ObjectiveAssistanceDecision.Refine:
                    await context.SendMessageAsync(
                        response.Input
                            ?? throw new InvalidOperationException("Refinement input required."),
                        cancellationToken: cancellationToken
                    );
                    break;
                case ObjectiveAssistanceDecision.Apply:
                case ObjectiveAssistanceDecision.Discard:
                    await context.YieldOutputAsync(
                        new ObjectiveAssistanceOutcome(
                            response.Decision == ObjectiveAssistanceDecision.Apply
                        ),
                        cancellationToken
                    );
                    break;
                default:
                    throw new InvalidOperationException("Unknown objective assistance decision.");
            }
        }
    }
}
