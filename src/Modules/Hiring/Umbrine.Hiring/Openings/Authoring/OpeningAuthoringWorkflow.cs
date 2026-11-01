using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.Hiring.Openings.Authoring;

/// <summary>Composes planning, shared criterion drafting and native human review in one checkpointed graph.</summary>
internal static partial class OpeningAuthoringWorkflow
{
    public const string DefinitionVersion = "opening-authoring-v5";
    private const string StateScope = DefinitionVersion;

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null,
        IList<AITool>? tools = null,
        OpeningScopeReferences? references = null,
        ChatHistoryProvider? criterionHistory = null,
        int maximumCriterionDrafts = 100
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
        var plan = new PrepareCriterionTasks(references);
        var criteria = new CriterionDraftBatchSteps(
            client,
            model,
            criterionHistory,
            maximumCriterionDrafts
        );
        var assemble = new AssembleProposal(references);
        var review = RequestPort.Create<OpeningReviewRequest, OpeningReviewResponse>(
            "opening-review"
        );
        var decide = new ReviewDecision();
        var builder = criteria
            .AddTo(new WorkflowBuilder(prepare))
            .WithName(DefinitionVersion)
            .AddEdge(prepare, planner)
            .AddEdge(planner, plan)
            .AddEdge(plan, criteria.Input);
        foreach (var output in criteria.Outputs)
            builder.AddEdge(output, assemble);

        return builder
            .AddEdge(assemble, review)
            .AddEdge(review, decide)
            .AddEdge(decide, prepare)
            .AddEdge(decide, review)
            .WithOutputFrom(decide)
            .Build();
    }
}
