using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Interviews.Reports.Authoring;

public static class InterviewReportWorkflow
{
    public const string CheckpointVersion = "interview-report-authoring-v1";

    /// <summary>Provenance for new operations; compatible edits must not change CheckpointVersion or executor identities.</summary>
    public static AuthoringExecutionRevision ExecutionRevision { get; } =
        new(CheckpointVersion, 8, [InterviewReportDraftAgent.PromptVersion]);

    public static Workflow Build(
        IChatClient client,
        string model,
        ChatOptions? options = null,
        ChatHistoryProvider? history = null
    ) =>
        ReviewedDraftWorkflow.Build<
            InterviewReportDraftInput,
            InterviewReportContent,
            InterviewReportReviewRequest
        >(
            CheckpointVersion,
            InterviewReportDraftAgent.Create(client, model, options, history),
            InterviewReportDraftAgent.CreateMessage,
            InterviewReportDraftAgent.ReadProposal,
            proposal => new(proposal)
        );
}
