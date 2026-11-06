using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent.Authoring;

/// <summary>Native single-item drafting and durable typed human review.</summary>
public static class InterviewContentAuthoringWorkflow
{
    public const string CheckpointVersion = "interview-content-authoring-v5";

    /// <summary>Provenance for new operations; compatible edits must not change CheckpointVersion or executor identities.</summary>
    public static AuthoringExecutionRevision ExecutionRevision { get; } =
        new(CheckpointVersion, 2, [InterviewContentDraftAgent.PromptVersion]);

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    ) =>
        ReviewedDraftWorkflow.Build<
            InterviewContentDraftInput,
            InterviewContentProposal,
            InterviewContentReviewRequest
        >(
            CheckpointVersion,
            InterviewContentDraftAgent.Create(client, model, options, history),
            InterviewContentDraftAgent.CreateMessage,
            (response, input) =>
                InterviewContentDraftAgent.ReadProposal(response, input.Criteria, input.Library),
            proposal => new(proposal)
        );
}
