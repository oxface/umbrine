using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.Assistance;

/// <summary>Native execution-head fields shared by Growth's privately owned draft conversations.</summary>
/// <remarks>Implementations retain their own persistence shape and source-admission contract.</remarks>
internal interface IGrowthDraftState
{
    Guid Id { get; }
    string Model { get; }
    string WorkflowVersion { get; }
    string Deployment { get; set; }
    string? SessionId { get; set; }
    string? CheckpointId { get; set; }
    string? RequestId { get; set; }
}

internal enum GrowthDraftAction
{
    Adopt = 1,
    Refine = 2,
    Discard = 3,
}

internal sealed record GrowthDraftDefinition<TInput, TReview, TResponse, TOutcome>(
    string Version,
    string HistoryScope,
    Func<IChatClient, string, ChatHistoryProvider, Workflow> Build,
    Func<GrowthDraftAction, TInput?, TResponse> Response,
    Func<TOutcome, bool> Adopted,
    Func<Exception> Unavailable
)
    where TInput : class
    where TReview : class
    where TResponse : class
    where TOutcome : class;

/// <summary>Shares native allowance, history, checkpoint recovery and no-inference decisions across Growth agents.</summary>
/// <remarks>The caller must authorize and serialize its private conversation in an open transaction.
/// This runtime neither admits business sources nor writes business content. Existing workflow identities are retained.</remarks>
internal sealed class GrowthDraftRuntime(
    GrowthDbContext db,
    IDbContextFactory<GrowthDbContext> contexts,
    IInferenceChatClients clients,
    IInferenceAllowance allowance
)
{
    /// <summary>Admits complete current input through the existing native estimator before any private run is created.</summary>
    internal static void ValidateInput<TInput>(
        TInput input,
        Func<TInput, ChatMessage> createMessage
    )
    {
        try
        {
            createMessage(input);
        }
        catch (ArgumentException)
        {
            throw new GrowthValidationException("growth.assistance.input-too-long");
        }
    }

    internal async Task<TReview?> RunAsync<TInput, TReview, TResponse, TOutcome>(
        IGrowthDraftState row,
        TInput? input,
        GrowthDraftAction? action,
        GrowthDraftDefinition<TInput, TReview, TResponse, TOutcome> definition,
        CancellationToken cancellationToken
    )
        where TInput : class
        where TReview : class
        where TResponse : class
        where TOutcome : class
    {
        using IChatClient client = action is GrowthDraftAction.Adopt or GrowthDraftAction.Discard
            ? new ReviewOnlyClient()
            : clients.CreateMetered(row.Model, allowance, db.RequiredOrganization);
        if (action == null)
            row.Deployment = (
                client.GetService(typeof(ChatClientMetadata)) as ChatClientMetadata
            )?.DefaultModelId
                ?? row.Model;
        var graph = definition.Build(
            client,
            row.Deployment,
            new EfChatHistoryProvider<GrowthDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                definition.HistoryScope,
                reducer: AgentHistoryPolicy.CreateReducer()
            )
        );
        var checkpoints = NativeWorkflowExecution.Checkpoints(
            new EfCheckpointStore<GrowthDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                cancellationToken: cancellationToken
            )
        );
        void Observe(WorkflowEvent item)
        {
            if (item is not (WorkflowErrorEvent or ExecutorFailedEvent))
                return;
            var error = (item as WorkflowErrorEvent)?.Exception
                ?? (item as ExecutorFailedEvent)?.Data;
            if (error?.GetBaseException() is InferenceAllowanceException failure)
                throw failure;
            throw definition.Unavailable();
        }

        var observer = new WorkflowEventObserver(Observe);
        // The Gloaming stores save only their own rows.
        await db.SaveChangesAsync(cancellationToken);
        IReadOnlyList<WorkflowEvent> events;
        if (action == null)
            events = await NativeWorkflowExecution.StartAsync(
                graph,
                input!,
                checkpoints,
                observer,
                cancellationToken
            );
        else
        {
            if (
                row.WorkflowVersion != definition.Version
                || row.SessionId == null
                || row.CheckpointId == null
                || row.RequestId == null
            )
                throw new GrowthConflictException();
            events = await NativeWorkflowExecution.ResumeAsync<TReview, TResponse>(
                graph,
                new CheckpointInfo(row.SessionId, row.CheckpointId),
                checkpoints,
                row.RequestId,
                definition.Response(action.Value, input),
                observer,
                cancellationToken
            );
        }

        if (action is GrowthDraftAction.Adopt or GrowthDraftAction.Discard)
        {
            if (
                events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data is not TOutcome outcome
                || definition.Adopted(outcome) != (action == GrowthDraftAction.Adopt)
            )
                throw definition.Unavailable();
            return null;
        }

        var request = events.OfType<RequestInfoEvent>().Single().Request;
        if (!request.TryGetDataAs<TReview>(out var review))
            throw definition.Unavailable();
        var checkpoint = events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw definition.Unavailable();
        row.RequestId = request.RequestId;
        row.CheckpointId = checkpoint.CheckpointId;
        row.SessionId = checkpoint.SessionId;
        return review;
    }

    private sealed class ReviewOnlyClient : IChatClient
    {
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Review decisions cannot invoke inference.");

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Review decisions cannot invoke inference.");
    }
}
