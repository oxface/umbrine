using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Briefs;

namespace Umbrine.Hiring.Considerations.Briefs.Authoring;

public static class CandidateBriefWorkflow
{
    public const string DefinitionVersion = "candidate-brief-authoring-v1";

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    ) =>
        ReviewedDraftWorkflow.Build<
            CandidateBriefDraftInput,
            CandidateBriefContent,
            CandidateBriefReviewRequest
        >(
            DefinitionVersion,
            CandidateBriefDraftAgent.Create(client, model, options, history),
            CandidateBriefDraftAgent.CreateMessage,
            CandidateBriefDraftAgent.ReadProposal,
            proposal => new(proposal)
        );
}
