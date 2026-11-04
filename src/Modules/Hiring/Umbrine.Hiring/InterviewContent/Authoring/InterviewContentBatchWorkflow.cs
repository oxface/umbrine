using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent.Authoring;

/// <summary>Composes bulk proposals with the same native drafting/review graph as individual content.</summary>
public static class InterviewContentBatchWorkflow
{
    public const string DefinitionVersion = "interview-content-batch-v3";

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    ) =>
        ReviewedDraftWorkflow.Build<
            InterviewContentBatchInput,
            InterviewContentBatchProposal,
            InterviewContentBatchReviewRequest
        >(
            DefinitionVersion,
            InterviewContentDraftAgent.CreateBatch(client, model, options, history),
            InterviewContentDraftAgent.CreateBatchMessage,
            InterviewContentDraftAgent.ReadBatchProposal,
            proposal => new(proposal)
        );
}
