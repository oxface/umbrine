using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

public static class OpeningTypeAuthoringWorkflow
{
    public const string DefinitionVersion = "opening-type-authoring-v1";
    private const string StateScope = DefinitionVersion;

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null,
        IList<AITool>? tools = null,
        Action<OpeningTypeProposal>? validateReferences = null
    )
    {
        var prepare = new PrepareInput();
        var agent = new AIAgentBinding(
            OpeningTypeDraftAgent.Create(client, model, options, history, tools),
            new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
                EmitAgentUpdateEvents = false,
                EmitAgentResponseEvents = true,
            }
        );
        var proposal = new PrepareReview(validateReferences);
        var review = RequestPort.Create<OpeningTypeReviewRequest, OpeningTypeReviewResponse>(
            "opening-type-review"
        );
        var decide = new ReviewDecision();

        return new WorkflowBuilder(prepare)
            .WithName(DefinitionVersion)
            .AddEdge(prepare, agent)
            .AddEdge(agent, proposal)
            .AddEdge(proposal, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .AddEdge(decide, review)
            .WithOutputFrom(decide)
            .Build();
    }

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

    private sealed class PrepareReview(Action<OpeningTypeProposal>? validateReferences)
        : ChatProtocolExecutor(
            "opening-type-review-preparation",
            new() { AutoSendTurnToken = false }
        )
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
            base.ConfigureProtocol(protocolBuilder).SendsMessage<OpeningTypeReviewRequest>();

        protected override async ValueTask TakeTurnAsync(
            List<ChatMessage> messages,
            IWorkflowContext context,
            bool? emitEvents,
            CancellationToken cancellationToken = default
        )
        {
            var input =
                await context.ReadStateAsync<OpeningTypeDraftInput>(
                    "input",
                    StateScope,
                    cancellationToken
                ) ?? throw new InvalidOperationException("No opening-type input is available.");
            var proposal = OpeningTypeDraftAgent.ReadProposal(
                new AgentResponse(messages),
                input.RatingScale
            );
            validateReferences?.Invoke(proposal);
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
