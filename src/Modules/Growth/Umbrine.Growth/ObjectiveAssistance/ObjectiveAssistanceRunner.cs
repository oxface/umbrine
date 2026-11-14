using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.ObjectiveAssistance;

/// <summary>Executes native turns/checkpoints in the caller's transaction. No business source locks are acquired.</summary>
/// <remarks>Only the private conversation is serialized by the caller. After rollback discard this scoped runner and tracked state.</remarks>
internal sealed class ObjectiveAssistanceRunner(
    GrowthDbContext db,
    IInferenceChatClients clients,
    IInferenceAllowance allowance
)
{
    internal async Task RunAsync(
        ObjectiveAssistanceConversationRow row,
        ObjectiveAssistanceInput? input,
        ObjectiveAssistanceDecision? decision,
        CancellationToken cancellationToken
    )
    {
        // Apply/Discard restore the native request but can never invoke a provider or reserve allowance.
        using IChatClient client = decision
            is ObjectiveAssistanceDecision.Apply
                or ObjectiveAssistanceDecision.Discard
            ? new ReviewOnlyClient()
            : new AllowanceChatClient(
                clients.Create(row.Model),
                allowance,
                db.RequiredOrganization
            );
        if (decision is null)
            row.Deployment =
                (
                    client.GetService(typeof(ChatClientMetadata)) as ChatClientMetadata
                )?.DefaultModelId
                ?? row.Model;
        var graph = ObjectiveAssistanceWorkflow.Build(
            client,
            row.Deployment,
            new EfChatHistoryProvider<GrowthDbContext>(
                db,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                "growth-objective",
                reducer: AgentHistoryPolicy.CreateReducer()
            )
        );
        var checkpoints = NativeWorkflowExecution.Checkpoints(
            new EfCheckpointStore<GrowthDbContext>(
                db,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                cancellationToken
            )
        );
        IReadOnlyList<WorkflowEvent> events;
        if (decision is null)
            events = await NativeWorkflowExecution.StartAsync(
                graph,
                input!,
                checkpoints,
                Observe,
                cancellationToken
            );
        else
        {
            if (
                row.WorkflowVersion != ObjectiveAssistanceWorkflow.Version
                || row.SessionId is null
                || row.CheckpointId is null
                || row.RequestId is null
            )
                throw new GrowthConflictException();
            events = await NativeWorkflowExecution.ResumeAsync<
                ObjectiveAssistanceReview,
                ObjectiveAssistanceResponse
            >(
                graph,
                new CheckpointInfo(row.SessionId, row.CheckpointId),
                checkpoints,
                row.RequestId,
                new(decision.Value, input),
                Observe,
                cancellationToken
            );
        }

        if (decision is ObjectiveAssistanceDecision.Apply or ObjectiveAssistanceDecision.Discard)
        {
            if (
                events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data
                    is not ObjectiveAssistanceOutcome outcome
                || outcome.Applied != (decision == ObjectiveAssistanceDecision.Apply)
            )
                throw new ObjectiveAssistanceUnavailableException();
            return;
        }

        var request = events.OfType<RequestInfoEvent>().Single().Request;
        if (!request.TryGetDataAs<ObjectiveAssistanceReview>(out var review))
            throw new ObjectiveAssistanceUnavailableException();
        var checkpoint =
            events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw new ObjectiveAssistanceUnavailableException();
        row.Proposal = ObjectiveAssistanceProposalData.From(review.Proposal);
        row.RequestId = request.RequestId;
        row.CheckpointId = checkpoint.CheckpointId;
        row.SessionId = checkpoint.SessionId;
    }

    private static void Observe(WorkflowEvent item)
    {
        if (item is not (WorkflowErrorEvent or ExecutorFailedEvent))
            return;
        var error = (item as WorkflowErrorEvent)?.Exception ?? (item as ExecutorFailedEvent)?.Data;
        if (error?.GetBaseException() is InferenceAllowanceException allowanceFailure)
            throw allowanceFailure;
        throw new ObjectiveAssistanceUnavailableException();
    }

    private sealed class ReviewOnlyClient : IChatClient
    {
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Review decisions cannot run inference.");

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Review decisions cannot run inference.");
    }
}
