using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>A typed rubric task. SessionKey identifies its isolated working conversation.</summary>
internal sealed record CriterionDraftTask(string Key, string SessionKey, CriterionDraftInput Input);

internal sealed record CriterionDraftResult(string Key, CriterionDraft Content);

/// <summary>The canonical rubric-writing steps, shared by all Hiring authoring workflows.</summary>
/// <remarks>MAF owns the agent session, turn buffering and checkpoints. A new task session resets
/// native working history; the same session retains context for standalone criterion refinement.
/// This graph has no business writes or human-review decisions.</remarks>
internal sealed class CriterionDraftingSteps
{
    private const string StateScope = "criterion-drafting-v1";

    private readonly PrepareInput prepare = new();
    private readonly AIAgentBinding agent;
    private readonly ReadResult result = new();

    internal CriterionDraftingSteps(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    )
    {
        agent = new AIAgentBinding(
            CriterionDraftAgent.Create(client, model, options, history),
            new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
                EmitAgentUpdateEvents = false,
                EmitAgentResponseEvents = true,
            }
        );
    }

    internal ExecutorBinding Input => prepare;
    internal ExecutorBinding Output => result;

    /// <summary>Adds native edges to the owning graph without nesting execution/checkpoint managers.</summary>
    internal WorkflowBuilder AddTo(WorkflowBuilder builder) =>
        builder.AddEdge(prepare, agent).AddEdge(agent, result);

    [SendsMessage(typeof(ResetChatSignal))]
    [SendsMessage(typeof(List<ChatMessage>))]
    [SendsMessage(typeof(TurnToken))]
    private sealed class PrepareInput() : Executor<CriterionDraftTask>("criterion-task-input")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftTask task,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var previous = await context.ReadStateAsync<CriterionDraftTask>(
                "task",
                StateScope,
                cancellationToken
            );
            var message = CriterionDraftAgent.CreateMessage(task.Input);
            if (previous is not null && previous.SessionKey != task.SessionKey)
                await context.SendMessageAsync(
                    new ResetChatSignal(),
                    cancellationToken: cancellationToken
                );

            await context.QueueStateUpdateAsync("task", task, StateScope, cancellationToken);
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

    [SendsMessage(typeof(CriterionDraftResult))]
    private sealed class ReadResult()
        : ChatProtocolExecutor("criterion-task-result", new() { AutoSendTurnToken = false })
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
            base.ConfigureProtocol(protocolBuilder).SendsMessage<CriterionDraftResult>();

        protected override async ValueTask TakeTurnAsync(
            List<ChatMessage> messages,
            IWorkflowContext context,
            bool? emitEvents,
            CancellationToken cancellationToken = default
        )
        {
            var task =
                await context.ReadStateAsync<CriterionDraftTask>(
                    "task",
                    StateScope,
                    cancellationToken
                ) ?? throw new InvalidOperationException("No criterion task is available.");
            var content = CriterionDraftAgent.ReadProposal(
                new AgentResponse(messages),
                task.Input.RatingScale,
                task.Input.Scope
            );
            await context.SendMessageAsync(
                new CriterionDraftResult(task.Key, content),
                cancellationToken: cancellationToken
            );
        }
    }
}
