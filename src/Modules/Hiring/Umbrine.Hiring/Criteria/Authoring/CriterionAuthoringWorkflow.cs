using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria.Authoring;

public static class CriterionAuthoringWorkflow
{
    public const string DefinitionVersion = "criterion-authoring-v7";
    private const string StateScope = DefinitionVersion;

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    )
    {
        var prepare = new PrepareInput();
        var agent = new AIAgentBinding(
            CriterionDraftAgent.Create(client, model, options, history),
            new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
                EmitAgentUpdateEvents = false,
                EmitAgentResponseEvents = true,
            }
        );
        var proposal = new PrepareReview();
        var review = RequestPort.Create<CriterionReviewRequest, CriterionReviewResponse>(
            "criterion-review"
        );
        var decide = new ReviewDecision();

        return new WorkflowBuilder(prepare)
            .WithName(DefinitionVersion)
            .AddEdge(prepare, agent)
            .AddEdge(agent, proposal)
            .AddEdge(proposal, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .WithOutputFrom(decide)
            .Build();
    }

    [SendsMessage(typeof(List<ChatMessage>))]
    [SendsMessage(typeof(TurnToken))]
    private sealed class PrepareInput() : Executor<CriterionDraftInput>("criterion-input")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftInput input,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var message = CriterionDraftAgent.CreateMessage(input);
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

    private sealed class PrepareReview()
        : ChatProtocolExecutor("criterion-review-preparation", new() { AutoSendTurnToken = false })
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
            base.ConfigureProtocol(protocolBuilder).SendsMessage<CriterionReviewRequest>();

        protected override async ValueTask TakeTurnAsync(
            List<ChatMessage> messages,
            IWorkflowContext context,
            bool? emitEvents,
            CancellationToken cancellationToken = default
        )
        {
            var input =
                await context.ReadStateAsync<CriterionDraftInput>(
                    "input",
                    StateScope,
                    cancellationToken
                ) ?? throw new InvalidOperationException("No criterion input is available.");
            var proposal = CriterionDraftAgent.ReadProposal(
                new AgentResponse(messages),
                input.RatingScale,
                input.Scope
            );
            await context.QueueStateUpdateAsync(
                "proposal",
                proposal,
                StateScope,
                cancellationToken
            );
            await context.SendMessageAsync(
                new CriterionReviewRequest(proposal),
                cancellationToken: cancellationToken
            );
        }
    }

    [SendsMessage(typeof(CriterionDraftInput))]
    [YieldsOutput(typeof(CriterionAuthoringOutcome))]
    private sealed class ReviewDecision() : Executor<CriterionReviewResponse>("criterion-decision")
    {
        public override async ValueTask HandleAsync(
            CriterionReviewResponse response,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var proposal =
                await context.ReadStateAsync<CriterionDraft>(
                    "proposal",
                    StateScope,
                    cancellationToken
                ) ?? throw new InvalidOperationException("No proposal is awaiting review.");
            switch (response.Decision)
            {
                case CriterionReviewDecision.Accept:
                    await context.YieldOutputAsync(
                        new CriterionAuthoringOutcome(true, proposal),
                        cancellationToken
                    );
                    break;
                case CriterionReviewDecision.Discard:
                    await context.YieldOutputAsync(
                        new CriterionAuthoringOutcome(false, null),
                        cancellationToken
                    );
                    break;
                case CriterionReviewDecision.Refine:
                    ArgumentException.ThrowIfNullOrWhiteSpace(response.Feedback);
                    var input =
                        await context.ReadStateAsync<CriterionDraftInput>(
                            "input",
                            StateScope,
                            cancellationToken
                        )
                        ?? throw new InvalidOperationException(
                            "No input is available for refinement."
                        );
                    await context.SendMessageAsync(
                        input with
                        {
                            CurrentDraft = response.CurrentDraft ?? proposal,
                            Notes = response.CurrentNotes ?? input.Notes,
                            Scope = response.Scope ?? input.Scope,
                            RatingScale =
                                response
                                    .CurrentDraft?.Levels.Select(x => new RatingScaleLevel(
                                        x.Key,
                                        x.Label
                                    ))
                                    .ToArray()
                                ?? input.RatingScale,
                            Feedback = response.Feedback,
                        },
                        cancellationToken: cancellationToken
                    );
                    break;
                default:
                    throw new ArgumentException("Unknown review decision.");
            }
        }
    }
}
