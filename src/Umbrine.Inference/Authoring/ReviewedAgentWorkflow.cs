using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Umbrine.Inference.Authoring;

/// <summary>Composes a native one-agent graph and typed human review, without owning domain state or scheduling.</summary>
/// <remarks>Each caller supplies a stable definition identity and domain-specific input/proposal admission.
/// MAF owns agent turns, session history, pending requests and checkpoint restoration.</remarks>
public static class ReviewedAgentWorkflow
{
    public static Workflow Build<TInput, TProposal, TReview, TResponse>(
        string definition,
        AIAgent agent,
        Func<TInput, ChatMessage> createMessage,
        Func<AgentResponse, TInput, TProposal> readProposal,
        Func<TProposal, TReview> createReview,
        Executor decide
    )
        where TInput : class
        where TProposal : class
        where TReview : class
        where TResponse : class
    {
        var prepare = new PrepareInput<TInput>(definition, createMessage);
        var result = new PrepareReview<TInput, TProposal, TReview>(
            definition,
            readProposal,
            createReview
        );
        return Build<TReview, TResponse>(definition, prepare, agent, result, decide);
    }

    /// <summary>Shares native graph composition while retaining the caller's persisted executor types and identities.</summary>
    public static Workflow Build<TReview, TResponse>(
        string definition,
        Executor prepare,
        AIAgent agent,
        Executor result,
        Executor decide
    )
        where TReview : class
        where TResponse : class
    {
        var binding = new AIAgentBinding(
            agent,
            new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
                EmitAgentUpdateEvents = false,
                EmitAgentResponseEvents = true,
            }
        );
        var review = RequestPort.Create<TReview, TResponse>("draft-review");
        return new WorkflowBuilder(prepare)
            .WithName(definition)
            .AddEdge(prepare, binding)
            .AddEdge(binding, result)
            .AddEdge(result, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .WithOutputFrom(decide)
            .Build();
    }

    [SendsMessage(typeof(List<ChatMessage>))]
    [SendsMessage(typeof(TurnToken))]
    private sealed class PrepareInput<TInput>(string scope, Func<TInput, ChatMessage> createMessage)
        : Executor<TInput>("draft-input")
        where TInput : class
    {
        public override async ValueTask HandleAsync(
            TInput input,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var message = createMessage(input);
            await context.QueueStateUpdateAsync("input", input, scope, cancellationToken);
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

    private sealed class PrepareReview<TInput, TProposal, TReview>(
        string scope,
        Func<AgentResponse, TInput, TProposal> readProposal,
        Func<TProposal, TReview> createReview
    ) : ChatProtocolExecutor("draft-result", new() { AutoSendTurnToken = false })
        where TInput : class
        where TProposal : class
        where TReview : class
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder builder) =>
            base.ConfigureProtocol(builder).SendsMessage<TReview>();

        protected override async ValueTask TakeTurnAsync(
            List<ChatMessage> messages,
            IWorkflowContext context,
            bool? emitEvents,
            CancellationToken cancellationToken = default
        )
        {
            var input =
                await context.ReadStateAsync<TInput>("input", scope, cancellationToken)
                ?? throw new InvalidOperationException("No drafting input is available.");
            var proposal = readProposal(new AgentResponse(messages), input);
            await context.QueueStateUpdateAsync("proposal", proposal, scope, cancellationToken);
            await context.SendMessageAsync(
                createReview(proposal),
                cancellationToken: cancellationToken
            );
        }
    }
}
