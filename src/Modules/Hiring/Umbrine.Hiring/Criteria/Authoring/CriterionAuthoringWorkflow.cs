using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria.Authoring;

public static class CriterionAuthoringWorkflow
{
    public const string CheckpointVersion = "criterion-authoring-v9";
    private const string StateScope = CheckpointVersion;

    /// <summary>Provenance for new operations; compatible edits must not change CheckpointVersion or executor identities.</summary>
    public static AuthoringExecutionRevision ExecutionRevision { get; } =
        new(CheckpointVersion, 1, [CriterionDraftAgent.PromptVersion]);

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    )
    {
        var prepare = new PrepareInput();
        var draft = new CriterionDraftingSteps(client, model, options, history);
        var proposal = new PrepareReview();
        var review = RequestPort.Create<
            CriterionReviewRequest,
            AuthoringReviewResponse<CriterionDraftInput>
        >("criterion-review");
        var decide = new AuthoringReviewExecutor<CriterionDraftInput, CriterionDraft>(
            "criterion-decision",
            StateScope
        );

        return draft
            .AddTo(new WorkflowBuilder(prepare))
            .WithName(CheckpointVersion)
            .AddEdge(prepare, draft.Input)
            .AddEdge(draft.Output, proposal)
            .AddEdge(proposal, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .WithOutputFrom(decide)
            .Build();
    }

    [SendsMessage(typeof(CriterionDraftTask))]
    private sealed class PrepareInput() : Executor<CriterionDraftInput>("criterion-input")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftInput input,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            await context.QueueStateUpdateAsync("input", input, StateScope, cancellationToken);
            await context.SendMessageAsync(
                new CriterionDraftTask("criterion", "criterion", input),
                cancellationToken: cancellationToken
            );
        }
    }

    [SendsMessage(typeof(CriterionReviewRequest))]
    private sealed class PrepareReview()
        : Executor<CriterionDraftResult>("criterion-review-preparation")
    {
        public override async ValueTask HandleAsync(
            CriterionDraftResult result,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            await context.QueueStateUpdateAsync(
                "proposal",
                result.Content,
                StateScope,
                cancellationToken
            );
            await context.SendMessageAsync(
                new CriterionReviewRequest(result.Content),
                cancellationToken: cancellationToken
            );
        }
    }
}
