using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;

namespace Umbrine.Hiring.Openings.Authoring;

internal static partial class OpeningAuthoringWorkflow
{
    [SendsMessage(typeof(List<ChatMessage>))]
    [SendsMessage(typeof(TurnToken))]
    private sealed class PrepareInput() : Executor<OpeningDraftInput>("opening-input")
    {
        public override async ValueTask HandleAsync(
            OpeningDraftInput input,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var message = OpeningDraftAgent.CreateMessage(input);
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

    private sealed class PrepareCriterionTasks(OpeningScopeReferences references, int maximumDrafts)
        : ChatProtocolExecutor("opening-criterion-tasks", new() { AutoSendTurnToken = false })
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
            var input = await context.ReadStateAsync<OpeningDraftInput>(
                "input",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No authoring input is available.");
            var plan = OpeningDraftAgent.ReadPlan(new AgentResponse(messages));
            if (
                plan.Scope is { } scope
                && (
                    scope.AdditionalCriteria is null
                    || scope.AdditionalCriteria.Any(x =>
                        x is null
                        || x.Criterion is null
                        || x.Criterion.Action == CriterionSuggestionAction.Revise
                    )
                )
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
            var tasks = CriterionTaskPreparation.Prepare(
                plan.Scope?.AdditionalCriteria.Select(x => x.Criterion).ToArray() ?? [],
                input.PreviousProposal?.Scope?.AdditionalCriteria.Select(x => x.Criterion).ToArray()
                    ?? [],
                CriterionTaskPreparation.Source(
                    input.CurrentDraft.Description,
                    input.CurrentDraft.BackgroundNotes
                ),
                input.Feedback,
                input.RatingScale ?? CriterionRatingScales.Proficiency,
                references.Criteria,
                maximumDrafts
            );
            await context.QueueStateUpdateAsync("plan", plan, StateScope, cancellationToken);
            await context.SendMessageAsync(tasks, cancellationToken: cancellationToken);
        }
    }

    [SendsMessage(typeof(OpeningReviewRequest))]
    private sealed class AssembleProposal(
        OpeningScopeReferences references,
        OpeningSources? sources
    ) : Executor<CriterionDraftBatchResult>("opening-assemble")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftBatchResult batch,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var input = await context.ReadStateAsync<OpeningDraftInput>(
                "input",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No authoring input is available.");
            var plan = await context.ReadStateAsync<OpeningPlan>(
                "plan",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No authoring plan is available.");
            var previous = input
                .PreviousProposal?.Scope?.AdditionalCriteria.Select(x => x.Criterion)
                .ToArray()
                ?? [];
            var scope = plan.Scope is null
                ? null
                : new OpeningScopeProposal(
                    plan.Scope.OpeningType,
                    plan.Scope.AdditionalCriteria.Select(
                            x => new OpeningAdditionalCriterionProposal(
                                CriterionTaskPreparation.Complete(x.Criterion, previous, batch),
                                x.TargetLevelKey,
                                x.Priority,
                                x.AssessmentNotes
                            )
                        )
                        .ToArray()
                );
            var proposal = new OpeningProposal(
                plan.Name,
                plan.Description,
                plan.Requirements.ToArray(),
                scope
            );
            var source = scope is null
                ? input.Source
                : await ResolveScopeSourceAsync(scope, input, cancellationToken);
            OpeningProposalRules.Validate(proposal, source, input.RatingScale);
            await context.QueueStateUpdateAsync(
                "proposal",
                proposal,
                StateScope,
                cancellationToken
            );
            await context.SendMessageAsync(
                new OpeningReviewRequest(proposal),
                cancellationToken: cancellationToken
            );
        }

        /// <summary>Targets are checked against the rubric adoption keeps, including saved revision selections.</summary>
        private async Task<OpeningSource> ResolveScopeSourceAsync(
            OpeningScopeProposal scope,
            OpeningDraftInput input,
            CancellationToken cancellationToken
        )
        {
            if (sources is not null)
                return await sources.ResolveProposalAsync(
                    references,
                    scope,
                    input.CurrentDraft.Requirements,
                    cancellationToken
                );

            // Evaluation graphs have no Hiring sources; refuse rather than review a selection-free rubric.
            if (input.CurrentDraft.Requirements.Any(x => x.RevisionOverride is not null))
                throw new InvalidOperationException(
                    "Saved revision selections need Opening source resolution."
                );

            return references.ResolveProposalSource(scope);
        }
    }
}
