using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent.Authoring;

/// <summary>Native single-author graph with typed human review and durable refinement.</summary>
public static class InterviewContentAuthoringWorkflow
{
    public const string DefinitionVersion = "interview-content-authoring-v2";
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
            InterviewContentDraftAgent.Create(client, model, options, history),
            new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
                EmitAgentUpdateEvents = false,
                EmitAgentResponseEvents = true,
            }
        );
        var result = new PrepareReview();
        var review = RequestPort.Create<
            InterviewContentReviewRequest,
            AuthoringReviewResponse<InterviewContentDraftInput>
        >("content-review");
        var decide = new AuthoringReviewExecutor<
            InterviewContentDraftInput,
            InterviewContentProposal
        >("content-decision", StateScope);
        return new WorkflowBuilder(prepare)
            .WithName(DefinitionVersion)
            .AddEdge(prepare, agent)
            .AddEdge(agent, result)
            .AddEdge(result, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .WithOutputFrom(decide)
            .Build();
    }

    [SendsMessage(typeof(List<ChatMessage>))]
    [SendsMessage(typeof(TurnToken))]
    private sealed class PrepareInput() : Executor<InterviewContentDraftInput>("content-input")
    {
        public override async ValueTask HandleAsync(
            InterviewContentDraftInput input,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var message = InterviewContentDraftAgent.CreateMessage(input);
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
        : ChatProtocolExecutor("content-result", new() { AutoSendTurnToken = false })
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
            base.ConfigureProtocol(protocolBuilder).SendsMessage<InterviewContentReviewRequest>();

        protected override async ValueTask TakeTurnAsync(
            List<ChatMessage> messages,
            IWorkflowContext context,
            bool? emitEvents,
            CancellationToken cancellationToken = default
        )
        {
            var input =
                await context.ReadStateAsync<InterviewContentDraftInput>(
                    "input",
                    StateScope,
                    cancellationToken
                )
                ?? throw new InvalidOperationException("No interview content input is available.");
            var proposal = InterviewContentDraftAgent.ReadProposal(
                new AgentResponse(messages),
                input.Criteria
            );
            await context.QueueStateUpdateAsync(
                "proposal",
                proposal,
                StateScope,
                cancellationToken
            );
            await context.SendMessageAsync(
                new InterviewContentReviewRequest(proposal),
                cancellationToken: cancellationToken
            );
        }
    }
}
