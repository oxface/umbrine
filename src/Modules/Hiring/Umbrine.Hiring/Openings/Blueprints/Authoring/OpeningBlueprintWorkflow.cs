using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Openings.Blueprints.Authoring;

public static class OpeningBlueprintWorkflow
{
    public const string DefinitionVersion = "opening-blueprint-authoring-v1";

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    ) =>
        ReviewedDraftWorkflow.Build<
            OpeningBlueprintDraftInput,
            OpeningBlueprintContent,
            OpeningBlueprintReviewRequest
        >(
            DefinitionVersion,
            OpeningBlueprintDraftAgent.Create(client, model, options, history),
            OpeningBlueprintDraftAgent.CreateMessage,
            OpeningBlueprintDraftAgent.ReadProposal,
            proposal => new(proposal)
        );
}
