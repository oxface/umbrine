using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Considerations.Preparation.Authoring.Tools;
using Umbrine.Hiring.Contracts.Considerations.Preparation;

namespace Umbrine.Hiring.Considerations.Preparation.Authoring;

public static class InterviewPreparationWorkflow
{
    public const string CheckpointVersion = "interview-preparation-authoring-v1";

    /// <summary>Provenance for new operations; compatible edits must not change CheckpointVersion or executor identities.</summary>
    public static AuthoringExecutionRevision ExecutionRevision { get; } =
        new(CheckpointVersion, 1, [InterviewPreparationDraftAgent.PromptVersion]);

    public static Workflow Build(
        IChatClient client,
        string model,
        PreparationCatalogueTools catalogue,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    ) =>
        ReviewedDraftWorkflow.Build<
            InterviewPreparationDraftInput,
            InterviewPreparationProposal,
            InterviewPreparationReviewRequest
        >(
            CheckpointVersion,
            InterviewPreparationDraftAgent.Create(client, model, catalogue, options, history),
            InterviewPreparationDraftAgent.CreateMessage,
            (response, input) =>
                InterviewPreparationDraftAgent.ReadProposal(response, input, catalogue),
            proposal => new(proposal)
        );
}
