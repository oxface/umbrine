using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Authoring.Tools;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

/// <summary>Starts or resumes the native authoring graph using its selected durable checkpoint.</summary>
/// <remarks>The caller owns authorization, conversation locking and an open transaction. Discard this scoped execution state after rollback.</remarks>
internal sealed partial class OpeningTypeWorkflowRunner(
    HiringDbContext db,
    IDbContextFactory<HiringDbContext> contexts,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    ICriteriaService criteria,
    ILogger<OpeningTypeWorkflowRunner> logger
)
{
    public async Task StartAsync(
        OpeningTypeConversationRow conversation,
        OpeningTypeDraftInput input,
        CancellationToken cancellationToken
    )
    {
        conversation.RatingScale = input.RatingScale.ToList();
        using var client = clients.CreateMetered(
            conversation.Model,
            allowance,
            db.RequiredOrganization
        );
        conversation.Deployment = (
            client.GetService(typeof(ChatClientMetadata)) as ChatClientMetadata
        )?.DefaultModelId
            ?? conversation.Model;
        var references = new ObservedCriterionReferences(conversation.Catalogue);
        var graph = BuildWorkflow(client, conversation, references);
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
        conversation.Proposal = CapturePendingReview(conversation, events);
        conversation.Catalogue = references.Entries;
    }

    public async Task RunDecisionAsync(
        OpeningTypeConversationRow conversation,
        AuthoringReviewResponse<OpeningTypeDraftInput> decision,
        CancellationToken cancellationToken
    )
    {
        if (
            conversation.WorkflowVersion != OpeningTypeAuthoringWorkflow.CheckpointVersion
            || conversation.CheckpointId is null
            || conversation.SessionId is null
        )
            throw new HiringConflictException();
        using var client = clients.CreateMetered(
            conversation.Model,
            allowance,
            db.RequiredOrganization
        );
        if (decision.Input is { } input)
            conversation.RatingScale = input.RatingScale.ToList();
        var references = new ObservedCriterionReferences(conversation.Catalogue);
        var graph = BuildWorkflow(client, conversation, references);
        // The Gloaming stores save only their own rows.
        await db.SaveChangesAsync(cancellationToken);
        var events = await NativeWorkflowExecution.ResumeAsync<
            OpeningTypeReviewRequest,
            AuthoringReviewResponse<OpeningTypeDraftInput>
        >(
            graph,
            new CheckpointInfo(conversation.SessionId, conversation.CheckpointId),
            CreateCheckpointManager(conversation, cancellationToken),
            conversation.RequestId ?? throw new HiringConflictException(),
            decision,
            new WorkflowEventObserver(ObserveWorkflowEvent),
            cancellationToken
        );
        if (decision.Decision is AuthoringReviewDecision.Refine or AuthoringReviewDecision.Accept)
        {
            var proposal = CapturePendingReview(conversation, events);
            if (decision.Decision == AuthoringReviewDecision.Refine)
                conversation.Proposal = proposal;
        }

        conversation.Catalogue = references.Entries;
        if (
            decision.Decision != AuthoringReviewDecision.Refine
            && (
                events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data
                    is not AuthoringReviewOutcome<OpeningTypeProposal> outcome
                || outcome.Accepted != (decision.Decision == AuthoringReviewDecision.Accept)
            )
        )
            throw new AuthoringUnavailableException("inference.failed");
    }

    private Workflow BuildWorkflow(
        IChatClient client,
        OpeningTypeConversationRow conversation,
        ObservedCriterionReferences references
    ) =>
        OpeningTypeAuthoringWorkflow.Build(
            client,
            conversation.Deployment,
            history: new EfChatHistoryProvider<HiringDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                "hiring-opening-type",
                reducer: AuthoringHistoryPolicy.CreateReducer()
            ),
            tools: new CriterionCatalogueTools(criteria, references).CreateTools(),
            references: references,
            criterionHistory: new EfChatHistoryProvider<HiringDbContext>(
                db,
                contexts,
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                "hiring-criterion-drafting",
                reducer: AuthoringHistoryPolicy.CreateReducer()
            )
        );

    private CheckpointManager CreateCheckpointManager(
        OpeningTypeConversationRow conversation,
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
        Message = "OpeningType workflow failed with {EventType}"
    )]
    private static partial void LogWorkflowFailure(ILogger logger, string eventType);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "OpeningType workflow executor {ExecutorId}: {EventType}"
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

    private static OpeningTypeProposal CapturePendingReview(
        OpeningTypeConversationRow conversation,
        IReadOnlyList<WorkflowEvent> events
    )
    {
        var request = events.OfType<RequestInfoEvent>().Single().Request;
        if (!request.TryGetDataAs<OpeningTypeReviewRequest>(out var data))
            throw new AuthoringUnavailableException("inference.failed");
        var checkpoint = events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw new AuthoringUnavailableException("inference.failed");
        conversation.RequestId = request.RequestId;
        conversation.CheckpointId = checkpoint.CheckpointId;
        conversation.SessionId = checkpoint.SessionId;
        return data.Proposal;
    }
}
