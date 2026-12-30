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
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>Starts or resumes the native authoring graph using its selected durable checkpoint.</summary>
/// <remarks>The caller owns authorization, conversation locking and an open transaction. Discard this scoped execution state after rollback.</remarks>
internal sealed partial class CriterionWorkflowRunner(
    HiringDbContext db,
    IDbContextFactory<HiringDbContext> contexts,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ILogger<CriterionWorkflowRunner> logger
)
{
    public async Task StartAsync(
        CriterionConversationRow conversation,
        CriterionDraftInput input,
        CriterionDraft current,
        CancellationToken cancellationToken
    )
    {
        using var client = clients.CreateMetered(
            conversation.Model,
            allowance,
            db.RequiredOrganization
        );
        conversation.Deployment = (
            client.GetService(typeof(ChatClientMetadata)) as ChatClientMetadata
        )?.DefaultModelId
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
        CapturePendingReview(conversation, events, current);
    }

    public async Task RunDecisionAsync(
        CriterionConversationRow conversation,
        AuthoringReviewResponse<CriterionDraftInput> decision,
        CriterionDraft? current,
        CancellationToken cancellationToken
    )
    {
        if (
            conversation.WorkflowVersion != CriterionAuthoringWorkflow.CheckpointVersion
            || conversation.CheckpointId is null
            || conversation.SessionId is null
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
            CriterionReviewRequest,
            AuthoringReviewResponse<CriterionDraftInput>
        >(
            graph,
            new CheckpointInfo(conversation.SessionId, conversation.CheckpointId),
            CreateCheckpointManager(conversation, cancellationToken),
            conversation.RequestId ?? throw new HiringConflictException(),
            decision,
            new WorkflowEventObserver(ObserveWorkflowEvent),
            cancellationToken
        );
        if (decision.Decision == AuthoringReviewDecision.Refine)
            CapturePendingReview(
                conversation,
                events,
                current ?? throw new HiringConflictException()
            );
        else if (
            events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data
                is not AuthoringReviewOutcome<CriterionDraft> outcome
            || outcome.Accepted != (decision.Decision == AuthoringReviewDecision.Accept)
        )
            throw new AuthoringUnavailableException("inference.failed");
    }

    private Workflow BuildWorkflow(IChatClient client, CriterionConversationRow conversation) =>
        CriterionAuthoringWorkflow.Build(
            client,
            conversation.Deployment,
            history: new EfChatHistoryProvider<HiringDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                "hiring-criterion",
                reducer: AuthoringHistoryPolicy.CreateReducer()
            )
        );

    private CheckpointManager CreateCheckpointManager(
        CriterionConversationRow conversation,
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
        Message = "Criterion workflow failed with {EventType}"
    )]
    private static partial void LogWorkflowFailure(ILogger logger, string eventType);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Criterion workflow executor {ExecutorId}: {EventType}"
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
        CriterionConversationRow conversation,
        IReadOnlyList<WorkflowEvent> events,
        CriterionDraft current
    )
    {
        var request = events.OfType<RequestInfoEvent>().Single().Request;
        if (!request.TryGetDataAs<CriterionReviewRequest>(out var data))
            throw new AuthoringUnavailableException("inference.failed");
        var checkpoint = events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw new AuthoringUnavailableException("inference.failed");
        var proposal = conversation.Scope switch
        {
            CriterionProposalScope.Description => current with
            {
                Description = data.Proposal.Description,
            },
            CriterionProposalScope.Rubric => current with { Levels = data.Proposal.Levels },
            _ => data.Proposal,
        };
        conversation.Proposal = proposal;
        conversation.RequestId = request.RequestId;
        conversation.CheckpointId = checkpoint.CheckpointId;
        conversation.SessionId = checkpoint.SessionId;
    }
}
