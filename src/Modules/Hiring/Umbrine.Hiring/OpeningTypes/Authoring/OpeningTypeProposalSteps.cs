using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

internal static partial class OpeningTypeAuthoringWorkflow
{
    [SendsMessage(typeof(List<ChatMessage>))]
    [SendsMessage(typeof(TurnToken))]
    private sealed class PrepareInput() : Executor<OpeningTypeDraftInput>("opening-type-input")
    {
        public override async ValueTask HandleAsync(
            OpeningTypeDraftInput input,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var message = OpeningTypeDraftAgent.CreateMessage(input);
            await context.QueueStateUpdateAsync("input", input, StateScope, cancellationToken);
            await context.SendMessageAsync(
                new List<ChatMessage> { message },
                cancellationToken: cancellationToken
            );
            await context.SendMessageAsync(
                new TurnToken(emitEvents: false),
                cancellationToken: cancellationToken
            );
        }
    }

    private sealed class PrepareCriterionTasks(
        ObservedCriterionReferences references,
        int maximumDrafts
    ) : ChatProtocolExecutor("opening-type-criterion-tasks", new() { AutoSendTurnToken = false })
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
            base.ConfigureProtocol(protocolBuilder).SendsMessage<CriterionDraftBatch>();

        protected override async ValueTask TakeTurnAsync(
            List<ChatMessage> messages,
            IWorkflowContext context,
            bool? emitEvents,
            CancellationToken cancellationToken = default
        )
        {
            var input = await context.ReadStateAsync<OpeningTypeDraftInput>(
                "input",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No authoring input is available.");
            var plan = OpeningTypeDraftAgent.ReadPlan(new AgentResponse(messages));
            if (plan.Criteria is null || plan.Criteria.Any(x => x is null))
                throw new InferenceException(InferenceFailure.InvalidOutput);
            var tasks = CriterionTaskPreparation.Prepare(
                plan.Criteria,
                input.PreviousProposal?.Criteria.ToArray() ?? [],
                CriterionTaskPreparation.Source(
                    input.CurrentDraft.Description,
                    input.CurrentDraft.BackgroundNotes
                ),
                input.Feedback,
                input.RatingScale,
                references,
                maximumDrafts
            );
            await context.QueueStateUpdateAsync("plan", plan, StateScope, cancellationToken);
            await context.SendMessageAsync(tasks, cancellationToken: cancellationToken);
        }
    }

    [SendsMessage(typeof(OpeningTypeReviewRequest))]
    private sealed class AssembleProposal(ObservedCriterionReferences references)
        : Executor<CriterionDraftBatchResult>("opening-type-assemble")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftBatchResult batch,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var input = await context.ReadStateAsync<OpeningTypeDraftInput>(
                "input",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No authoring input is available.");
            var plan = await context.ReadStateAsync<OpeningTypePlan>(
                "plan",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No authoring plan is available.");
            var previous = input.PreviousProposal?.Criteria.ToArray() ?? [];
            var proposal = new OpeningTypeProposal(
                plan.Name,
                plan.Description,
                plan.Criteria.Select(x => CriterionTaskPreparation.Complete(x, previous, batch))
                    .ToArray()
            );
            OpeningTypeProposalRules.Validate(proposal, input.RatingScale);
            references.ValidateObservedReferences(proposal.Criteria);
            await context.QueueStateUpdateAsync(
                "proposal",
                proposal,
                StateScope,
                cancellationToken
            );
            await context.SendMessageAsync(
                new OpeningTypeReviewRequest(proposal),
                cancellationToken: cancellationToken
            );
        }
    }
}
