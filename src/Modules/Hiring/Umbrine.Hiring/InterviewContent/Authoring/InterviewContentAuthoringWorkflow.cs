using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent.Authoring;

/// <summary>Native single-item drafting and durable typed human review.</summary>
public static class InterviewContentAuthoringWorkflow
{
    public const string DefinitionVersion = "interview-content-authoring-v5";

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
            DefinitionVersion,
            InterviewContentDraftAgent.Create(client, model, options, history),
            InterviewContentDraftAgent.CreateMessage,
            (response, input) =>
                InterviewContentDraftAgent.ReadProposal(response, input.Criteria, input.Library),
            proposal => new(proposal)
        );
}
