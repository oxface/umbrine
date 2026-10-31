using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.OpeningTypes.Authoring.Tools;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

/// <summary>Starts or resumes the native authoring graph using its selected durable checkpoint.</summary>
/// <remarks>The caller owns authorization, conversation locking and an open transaction. Discard this scoped execution state after rollback.</remarks>
internal sealed partial class OpeningTypeWorkflowRunner(
    HiringDbContext db,
    IHiringChatClientFactory clients,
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
        using var client = new AllowanceChatClient(
            clients.Create(conversation.Model),
            allowance,
            db.RequiredOrganization
        );
        conversation.Deployment =
            (client.GetService(typeof(ChatClientMetadata)) as ChatClientMetadata)?.DefaultModelId
            ?? conversation.Model;
        var references = new ObservedCriterionReferences(conversation.CatalogueJson);
        var graph = BuildWorkflow(client, conversation, references);
        var manager = CreateCheckpointManager(conversation, cancellationToken);
        var events = await NativeWorkflowExecution.StartAsync(
            graph,
            input,
            manager,
            ObserveWorkflowEvent,
            cancellationToken
        );
        conversation.ProposalJson = JsonSerializer.Serialize(
            CapturePendingReview(conversation, events)
        );
        conversation.CatalogueJson = references.Serialize();
    }

    public async Task RunDecisionAsync(
        OpeningTypeConversationRow conversation,
        OpeningTypeReviewResponse decision,
        CancellationToken cancellationToken
    )
    {
        if (
            conversation.WorkflowVersion != OpeningTypeAuthoringWorkflow.DefinitionVersion
            || conversation.CheckpointId is null
            || conversation.SessionId is null
        )
            throw new HiringConflictException();
        using var client = new AllowanceChatClient(
            clients.Create(conversation.Model),
            allowance,
            db.RequiredOrganization
        );
        var references = new ObservedCriterionReferences(conversation.CatalogueJson);
        var graph = BuildWorkflow(client, conversation, references);
        var events = await NativeWorkflowExecution.ResumeAsync<
            OpeningTypeReviewRequest,
            OpeningTypeReviewResponse
        >(
            graph,
            new CheckpointInfo(conversation.SessionId, conversation.CheckpointId),
            CreateCheckpointManager(conversation, cancellationToken),
            conversation.RequestId ?? throw new HiringConflictException(),
            decision,
            ObserveWorkflowEvent,
            cancellationToken
        );
        if (
            decision.Decision
            is OpeningTypeReviewDecision.Refine
                or OpeningTypeReviewDecision.Accept
        )
        {
            var proposal = CapturePendingReview(conversation, events);
            if (decision.Decision == OpeningTypeReviewDecision.Refine)
                conversation.ProposalJson = JsonSerializer.Serialize(proposal);
        }

        conversation.CatalogueJson = references.Serialize();
        if (
            decision.Decision != OpeningTypeReviewDecision.Refine
            && (
                events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data
                    is not OpeningTypeAuthoringOutcome outcome
                || outcome.Accepted != (decision.Decision == OpeningTypeReviewDecision.Accept)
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
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                "hiring-opening-type",
                reducer: AuthoringHistoryPolicy.CreateReducer()
            ),
            tools: new OpeningTypeCriterionTools(criteria, references).CreateTools(),
            validateReferences: references.ValidateObservedReferences
        );

    private CheckpointManager CreateCheckpointManager(
        OpeningTypeConversationRow conversation,
        CancellationToken cancellationToken
    ) =>
        NativeWorkflowExecution.Checkpoints(
            new EfCheckpointStore<HiringDbContext>(
                db,
                db.RequiredOrganizationKey,
                conversation.Id.ToString("D"),
                cancellationToken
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
            var failure =
                (item as WorkflowErrorEvent)?.Exception ?? (item as ExecutorFailedEvent)?.Data;
            if (failure?.GetBaseException() is InferenceAllowanceException)
                throw new InferenceAllowanceException();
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
        var checkpoint =
            events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw new AuthoringUnavailableException("inference.failed");
        conversation.RequestId = request.RequestId;
        conversation.CheckpointId = checkpoint.CheckpointId;
        conversation.SessionId = checkpoint.SessionId;
        return data.Proposal;
    }
}
