using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.Hiring.Openings.Authoring;

/// <summary>Composes planning, shared criterion drafting and native human review in one checkpointed graph.</summary>
internal static partial class OpeningAuthoringWorkflow
{
    public const string CheckpointVersion = "opening-authoring-v6";
    private const string StateScope = CheckpointVersion;

    /// <summary>Provenance for new operations; compatible edits must not change CheckpointVersion or executor identities.</summary>
    public static AuthoringExecutionRevision ExecutionRevision { get; } =
        new(
            CheckpointVersion,
            2,
            [OpeningDraftAgent.PromptVersion, CriterionDraftAgent.PromptVersion]
        );

    // Production graphs supply sources so scope validation applies saved revision selections.
    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null,
        IList<AITool>? tools = null,
        OpeningScopeReferences? references = null,
        ChatHistoryProvider? criterionHistory = null,
        int maximumCriterionDrafts = CriterionDraftBatchSteps.MaximumDrafts,
        OpeningSources? sources = null
    )
    {
        references ??= new([], []);
        var prepare = new PrepareInput();
        var planner = new AIAgentBinding(
            OpeningDraftAgent.Create(client, model, options, history, tools),
            new AIAgentHostOptions
            {
                ForwardIncomingMessages = false,
                EmitAgentUpdateEvents = false,
                EmitAgentResponseEvents = true,
            }
        );
        var plan = new PrepareCriterionTasks(references, maximumCriterionDrafts);
        var criteria = new CriterionDraftBatchSteps(
            client,
            model,
            criterionHistory,
            maximumCriterionDrafts
        );
        var assemble = new AssembleProposal(references, sources);
        var review = RequestPort.Create<
            OpeningReviewRequest,
            AuthoringReviewResponse<OpeningDraftInput>
        >("opening-review");
        var decide = new AuthoringReviewExecutor<OpeningDraftInput, OpeningProposal>(
            "opening-decision",
            StateScope
        );
        var continueReview = new ContinueReview();
        var builder = criteria
            .AddTo(new WorkflowBuilder(prepare))
            .WithName(CheckpointVersion)
            .AddEdge(prepare, planner)
            .AddEdge(planner, plan)
            .AddEdge(plan, criteria.Input);
        foreach (var output in criteria.Outputs)
            builder.AddEdge(output, assemble);

        return builder
            .AddEdge(assemble, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .AddEdge(decide, continueReview)
            .AddEdge(continueReview, review)
            .WithOutputFrom(decide)
            .Build();
    }
}
