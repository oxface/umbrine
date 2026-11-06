using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Briefs;

namespace Umbrine.Hiring.Considerations.Briefs.Authoring;

public static class CandidateBriefWorkflow
{
    public const string CheckpointVersion = "candidate-brief-authoring-v3";

    /// <summary>Provenance for new operations; compatible edits must not change CheckpointVersion or executor identities.</summary>
    public static AuthoringExecutionRevision ExecutionRevision { get; } =
        new(CheckpointVersion, 1, [CandidateBriefDraftAgent.PromptVersion]);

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
            CheckpointVersion,
            CandidateBriefDraftAgent.Create(client, model, options, history),
            CandidateBriefDraftAgent.CreateMessage,
            CandidateBriefDraftAgent.ReadProposal,
            proposal => new(proposal)
        );
}
