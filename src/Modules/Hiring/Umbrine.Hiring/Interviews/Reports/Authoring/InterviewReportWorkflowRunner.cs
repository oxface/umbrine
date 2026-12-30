using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Interviews.Reports.Authoring;

/// <summary>Starts or resumes the native authoring graph using its selected durable checkpoint.</summary>
/// <remarks>The caller owns authorization, conversation locking and an open transaction. Discard this scoped execution state after rollback.</remarks>
internal sealed partial class InterviewReportWorkflowRunner(
    HiringDbContext db,
    IDbContextFactory<HiringDbContext> contexts,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ILogger<InterviewReportWorkflowRunner> logger
)
{
    public async Task StartAsync(
        InterviewReportConversationRow conversation,
        InterviewReportDraftInput input,
        CancellationToken cancellationToken
    )
    {
        using var client = clients.CreateMetered(
            conversation.Model,
            allowance,
            db.RequiredOrganization
        );
        if (conversation.CheckpointId is null)
            conversation.Deployment = client.GetService<ChatClientMetadata>()?.DefaultModelId
                ?? conversation.Model;

        var graph = BuildWorkflow(client, conversation);
        var manager = CreateCheckpointManager(conversation, cancellationToken);
        // The Gloaming stores save only their own rows.
        await db.SaveChangesAsync(cancellationToken);
        var events = await NativeWorkflowExecution.StartAsync(
            graph,
            input,
            manager,
            new WorkflowEventObserver(ObserveWorkflowEvent),
            cancellationToken
        );
        CapturePendingReview(conversation, events);
    }

    public async Task RunDecisionAsync(
        InterviewReportConversationRow conversation,
        AuthoringReviewResponse<InterviewReportDraftInput> decision,
        CancellationToken cancellationToken
    )
    {
        if (
            conversation.WorkflowVersion != InterviewReportWorkflow.CheckpointVersion
            || conversation.CheckpointId is null
            || conversation.NativeSessionId is null
        )
            throw new HiringConflictException();
        using var client = clients.CreateMetered(
            conversation.Model,
            allowance,
            db.RequiredOrganization
        );
        var graph = BuildWorkflow(client, conversation);
        // The Gloaming stores save only their own rows.
        await db.SaveChangesAsync(cancellationToken);
        var events = await NativeWorkflowExecution.ResumeAsync<
            InterviewReportReviewRequest,
            AuthoringReviewResponse<InterviewReportDraftInput>
        >(
            graph,
            new CheckpointInfo(conversation.NativeSessionId, conversation.CheckpointId),
            CreateCheckpointManager(conversation, cancellationToken),
            conversation.RequestId ?? throw new HiringConflictException(),
            decision,
            new WorkflowEventObserver(ObserveWorkflowEvent),
            cancellationToken
        );
        if (decision.Decision == AuthoringReviewDecision.Refine)
            CapturePendingReview(conversation, events);
        else if (
            events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data
                is not AuthoringReviewOutcome<InterviewReportContent> outcome
            || outcome.Accepted != (decision.Decision == AuthoringReviewDecision.Accept)
        )
            throw new AuthoringUnavailableException("inference.failed");
    }

    private Workflow BuildWorkflow(
        IChatClient client,
        InterviewReportConversationRow conversation
    ) =>
        InterviewReportWorkflow.Build(
            client,
            conversation.Deployment,
            history: new EfChatHistoryProvider<HiringDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                "hiring-interview-report",
                reducer: AuthoringHistoryPolicy.CreateReducer()
            )
        );

    private CheckpointManager CreateCheckpointManager(
        InterviewReportConversationRow conversation,
        CancellationToken cancellationToken
    ) =>
        NativeWorkflowExecution.Checkpoints(
            new EfCheckpointStore<HiringDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                cancellationToken: cancellationToken
            )
        );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "InterviewReport workflow failed with {EventType}"
    )]
    private static partial void LogWorkflowFailure(ILogger logger, string eventType);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "InterviewReport workflow executor {ExecutorId}: {EventType}"
    )]
    private static partial void LogExecutor(ILogger logger, string executorId, string eventType);

    private void ObserveWorkflowEvent(WorkflowEvent item)
    {
        if (item is ExecutorInvokedEvent or ExecutorCompletedEvent)
            LogExecutor(logger, ((ExecutorEvent)item).ExecutorId, item.GetType().Name);

        if (item is WorkflowErrorEvent or ExecutorFailedEvent)
        {
            var failure = (item as WorkflowErrorEvent)?.Exception
                ?? (item as ExecutorFailedEvent)?.Data;
            if (failure?.GetBaseException() is InferenceAllowanceException allowanceFailure)
                throw allowanceFailure;
            LogWorkflowFailure(logger, item.GetType().Name);
            throw new AuthoringUnavailableException("inference.failed");
        }
    }

    private static void CapturePendingReview(
        InterviewReportConversationRow conversation,
        IReadOnlyList<WorkflowEvent> events
    )
    {
        var request = events.OfType<RequestInfoEvent>().Single().Request;
        if (!request.TryGetDataAs<InterviewReportReviewRequest>(out var data))
            throw new AuthoringUnavailableException("inference.failed");
        var checkpoint = events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw new AuthoringUnavailableException("inference.failed");
        conversation.Proposal = data.Proposal;
        conversation.RequestId = request.RequestId;
        conversation.CheckpointId = checkpoint.CheckpointId;
        conversation.NativeSessionId = checkpoint.SessionId;
    }
}
