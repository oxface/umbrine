using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Umbrine.Hiring.Criteria.Authoring;

internal sealed record CriterionDraftBatch(IReadOnlyList<CriterionDraftTask> Tasks);

internal sealed record CriterionDraftBatchResult(IReadOnlyList<CriterionDraftResult> Results);

/// <summary>Runs independent criterion tasks sequentially through the canonical native drafting steps.</summary>
/// <remarks>The pending tasks and completed typed results are checkpointed workflow state.
/// There is no agent-tool cache, hidden agent invocation or business mutation.</remarks>
internal sealed class CriterionDraftBatchSteps
{
    private const string StateScope = "criterion-batch-v1";

    /// <summary>The most specialist drafts one Opening or Opening type request may run.</summary>
    /// <remarks>Each draft is one provider call, so a request makes at most this many specialist calls
    /// plus the planner's model calls. A larger plan fails validation before its first specialist call.</remarks>
    internal const int MaximumDrafts = 20;

    private sealed record BatchState(
        IReadOnlyList<CriterionDraftTask> Tasks,
        CriterionDraftResult[] Results
    );

    private readonly StartBatch start;
    private readonly CriterionDraftingSteps draft;
    private readonly CollectResult collect = new();

    internal CriterionDraftBatchSteps(
        IChatClient client,
        string model,
        ChatHistoryProvider? history = null,
        int maximumTasks = MaximumDrafts
    )
    {
        start = new StartBatch(maximumTasks);
        draft = new CriterionDraftingSteps(client, model, history: history);
    }

    internal ExecutorBinding Input => start;
    internal ExecutorBinding[] Outputs => [start, collect];

    internal WorkflowBuilder AddTo(WorkflowBuilder builder) =>
        draft
            .AddTo(builder)
            .AddEdge(start, draft.Input)
            .AddEdge(draft.Output, collect)
            .AddEdge(collect, draft.Input);

    /// <summary>Builds a standalone native graph for task-batch evaluation and recovery checks.</summary>
    internal static Workflow Build(
        IChatClient client,
        string model,
        ChatHistoryProvider? history = null,
        int maximumTasks = MaximumDrafts
    )
    {
        var steps = new CriterionDraftBatchSteps(client, model, history, maximumTasks);
        return steps
            .AddTo(new WorkflowBuilder(steps.Input))
            .WithName(StateScope)
            .WithOutputFrom(steps.Outputs)
            .Build();
    }

    [SendsMessage(typeof(CriterionDraftTask))]
    [SendsMessage(typeof(CriterionDraftBatchResult))]
    [YieldsOutput(typeof(CriterionDraftBatchResult))]
    private sealed class StartBatch(int maximumTasks)
        : Executor<CriterionDraftBatch>("criterion-batch-start")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftBatch batch,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            if (
                batch.Tasks.Count > maximumTasks
                || batch.Tasks.Select(x => x.Key).Distinct().Count() != batch.Tasks.Count
            )
                throw new InvalidOperationException(
                    "Criterion task keys must be unique within a bounded batch."
                );

            await context.QueueStateUpdateAsync(
                "batch",
                new BatchState(batch.Tasks, []),
                StateScope,
                cancellationToken
            );
            if (batch.Tasks.Count == 0)
            {
                var result = new CriterionDraftBatchResult([]);
                await context.SendMessageAsync(result, cancellationToken: cancellationToken);
                await context.YieldOutputAsync(result, cancellationToken);
            }
            else
                await context.SendMessageAsync(
                    batch.Tasks[0],
                    cancellationToken: cancellationToken
                );
        }
    }

    [SendsMessage(typeof(CriterionDraftTask))]
    [SendsMessage(typeof(CriterionDraftBatchResult))]
    [YieldsOutput(typeof(CriterionDraftBatchResult))]
    private sealed class CollectResult() : Executor<CriterionDraftResult>("criterion-batch-collect")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftResult result,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            var state = await context.ReadStateAsync<BatchState>(
                "batch",
                StateScope,
                cancellationToken
            ) ?? throw new InvalidOperationException("No criterion batch is available.");
            if (
                state.Results.Length >= state.Tasks.Count
                || state.Tasks[state.Results.Length].Key != result.Key
            )
                throw new InvalidOperationException(
                    "The criterion result does not match the pending task."
                );

            CriterionDraftResult[] results = [.. state.Results, result];
            await context.QueueStateUpdateAsync(
                "batch",
                state with
                {
                    Results = results,
                },
                StateScope,
                cancellationToken
            );
            if (results.Length == state.Tasks.Count)
            {
                var completed = new CriterionDraftBatchResult(results);
                await context.SendMessageAsync(completed, cancellationToken: cancellationToken);
                await context.YieldOutputAsync(completed, cancellationToken);
            }
            else
                await context.SendMessageAsync(
                    state.Tasks[results.Length],
                    cancellationToken: cancellationToken
                );
        }
    }
}
