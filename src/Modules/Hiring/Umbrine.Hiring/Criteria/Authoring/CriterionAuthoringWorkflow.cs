using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria.Authoring;

public static class CriterionAuthoringWorkflow
{
    public const string DefinitionVersion = "criterion-authoring-v8";
    private const string StateScope = DefinitionVersion;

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
        var review = RequestPort.Create<CriterionReviewRequest, CriterionReviewResponse>(
            "criterion-review"
        );
        var decide = new ReviewDecision();

        return draft
            .AddTo(new WorkflowBuilder(prepare))
            .WithName(DefinitionVersion)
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
