using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Criteria.Authoring;

// Native MAF execution; the caller owns authorization, locking and the business transaction.
internal sealed partial class CriterionWorkflowRunner(
    HiringDbContext db,
    ICriterionChatClientFactory clients,
    IInferenceAllowance allowance,
    ILogger<CriterionWorkflowRunner> logger
)
{
    public async Task StartAsync(
        CriterionConversationRow row,
        CriterionDraftInput input,
        CriterionDraft current,
        CancellationToken token
    )
    {
        using var client = new AllowanceChatClient(
            clients.Create(row.Model),
            allowance,
            db.RequiredOrganization
        );
        row.Deployment =
            (client.GetService(typeof(ChatClientMetadata)) as ChatClientMetadata)?.DefaultModelId
            ?? row.Model;
        var graph = Graph(client, row);
        var manager = Manager(row, token);
        var events = await NativeWorkflowExecution.StartAsync(
            graph,
            input,
            manager,
            Observe,
            token
        );
        Capture(row, events, current);
    }

    public async Task RunDecisionAsync(
        CriterionConversationRow row,
        CriterionReviewResponse decision,
        CriterionDraft? current,
        CancellationToken token
    )
    {
        if (
            row.WorkflowVersion != CriterionAuthoringWorkflow.DefinitionVersion
            || row.CheckpointId is null
            || row.SessionId is null
        )
            throw new HiringConflictException();
        using var client = new AllowanceChatClient(
            clients.Create(row.Model),
            allowance,
            db.RequiredOrganization
        );
        var graph = Graph(client, row);
        var events = await NativeWorkflowExecution.ResumeAsync<
            CriterionReviewRequest,
            CriterionReviewResponse
        >(
            graph,
            new CheckpointInfo(row.SessionId, row.CheckpointId),
            Manager(row, token),
            row.RequestId ?? throw new HiringConflictException(),
            decision,
            Observe,
            token
        );
        if (decision.Decision == CriterionReviewDecision.Refine)
            Capture(row, events, current ?? throw new HiringConflictException());
        else if (
            events.OfType<WorkflowOutputEvent>().SingleOrDefault()?.Data
                is not CriterionAuthoringOutcome outcome
            || outcome.Accepted != (decision.Decision == CriterionReviewDecision.Accept)
        )
            throw new AuthoringUnavailableException("inference.failed");
    }

    private Workflow Graph(IChatClient client, CriterionConversationRow row) =>
        CriterionAuthoringWorkflow.Build(
            client,
            row.Deployment,
            history: new EfChatHistoryProvider<HiringDbContext>(
                db,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                "hiring-criterion"
            )
        );

    private CheckpointManager Manager(CriterionConversationRow row, CancellationToken token) =>
        NativeWorkflowExecution.Checkpoints(
            new EfCheckpointStore<HiringDbContext>(
                db,
                db.RequiredOrganizationKey,
                row.Id.ToString("D"),
                token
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

    private void Observe(WorkflowEvent item)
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

    private static void Capture(
        CriterionConversationRow row,
        IReadOnlyList<WorkflowEvent> events,
        CriterionDraft current
    )
    {
        var request = events.OfType<RequestInfoEvent>().Single().Request;
        if (!request.TryGetDataAs<CriterionReviewRequest>(out var data))
            throw new AuthoringUnavailableException("inference.failed");
        var checkpoint =
            events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo?.Checkpoint
            ?? throw new AuthoringUnavailableException("inference.failed");
        var proposal = row.Scope switch
        {
            CriterionProposalScope.Description => current with
            {
                Description = data.Proposal.Description,
            },
            CriterionProposalScope.Rubric => current with { Levels = data.Proposal.Levels },
            _ => data.Proposal,
        };
        row.ProposalJson = JsonSerializer.Serialize(proposal);
        row.RequestId = request.RequestId;
        row.CheckpointId = checkpoint.CheckpointId;
        row.SessionId = checkpoint.SessionId;
    }
}
