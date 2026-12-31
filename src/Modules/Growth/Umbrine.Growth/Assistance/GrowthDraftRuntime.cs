using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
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

    /// <summary>Runs one native turn or no-inference decision for a private draft conversation.</summary>
    /// <param name="row">The caller-locked conversation whose native execution head advances.</param>
    /// <param name="input">The currently admitted input for a drafting turn; null for adoption and discard.</param>
    /// <param name="action">
    /// The decision that resumes the selected checkpoint and working history. Null starts a fresh
    /// native session: the initial draft, or a refinement whose sources changed since the latest
    /// turn (<see cref="GrowthRefinementContext"/>).
    /// </param>
    /// <param name="definition">The flow's graph, history scope and decision mapping.</param>
    /// <param name="cancellationToken">Cancels the turn.</param>
    /// <remarks>
    /// A restart keeps the conversation's captured deployment, requires its workflow version to be
    /// current and replaces its selected checkpoint.
    /// </remarks>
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
        // A restart after a source change continues an existing conversation, so like a resume it
        // requires the conversation's workflow version to be current.
        if (action == null && row.CheckpointId != null && row.WorkflowVersion != definition.Version)
            throw new GrowthConflictException();

        using IChatClient client = action is GrowthDraftAction.Adopt or GrowthDraftAction.Discard
            ? new ReviewOnlyClient()
            : clients.CreateMetered(row.Model, allowance, db.RequiredOrganization);
        if (action == null && row.CheckpointId is null)
            row.Deployment = client.GetService<ChatClientMetadata>()?.DefaultModelId ?? row.Model;
        var graph = definition.Build(
            client,
            row.Deployment,
            new EfChatHistoryProvider<GrowthDbContext>(
                db,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                definition.HistoryScope,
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

        IReadOnlyList<WorkflowEvent> events;
        if (action == null)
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
                Observe,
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
