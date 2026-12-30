using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Criteria.Authoring;

internal sealed class CriterionConversations(
    HiringDbContext db,
    IDbContextFactory<HiringDbContext> contexts,
    ICriterionAuthoring authoring,
    CriterionAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    CriterionWorkflowRunner workflow
) : ICriterionConversations
{
    public async Task<CriterionAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<CriterionConversation?> GetLatestConversationAsync(
        string criterionSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(criterionSlug, cancellationToken);
        var criterion = target.Criterion;
        var owner = authorization.CurrentUserId;
        var row = await db
            .Conversations.AsNoTracking()
            .Where(x => x.CriterionId == criterion.Id && x.OwnerId == owner)
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, criterion.Version, cancellationToken);
    }

    public async Task<CriterionConversation> GenerateProposalAsync(
        string criterionSlug,
        GenerateCriterionProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        ValidateInstruction(request.Instruction, request.Scope);
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(criterionSlug, cancellationToken);
        var criterion = target.Criterion;
        criterion.EnsureVersionMatches(request.ExpectedVersion);
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        var input = CreateDraftInput(revision, request.Instruction, request.Scope);
        // Validate size/scale before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new CriterionConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            CriterionId = criterion.Id,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = criterion.Version,
            Scope = request.Scope,
            WorkflowVersion = CriterionAuthoringWorkflow.CheckpointVersion,
            Model = CriterionDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.Conversations.Add(row);
            await db.SaveChangesAsync(cancellationToken);
            await AppendTranscriptEntryAsync(
                row,
                "instruction",
                request.Instruction,
                cancellationToken
            );
            await AppendTranscriptEntryAsync(row, "activity", "preparing", cancellationToken);
            await preparation.CommitAsync(cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        row = await GetOwnedConversationForUpdateAsync(
            criterion.Id,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () => workflow.StartAsync(row, input, revision.ToDraft(), cancellationToken),
            cancellationToken
        );
        row.Status = "review";
        await AppendProposalForReviewAsync(row, cancellationToken);
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(criterion.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<CriterionConversation> RefineProposalAsync(
        string criterionSlug,
        Guid conversationId,
        RefineCriterionProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        ValidateInstruction(request.Instruction, request.Scope);
        var target = await authoring.GetTargetAsync(criterionSlug, cancellationToken);
        var criterion = target.Criterion;
        criterion.EnsureVersionMatches(request.ExpectedVersion);
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        var input = CreateDraftInput(revision, request.Instruction, request.Scope);
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            criterion.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (
            (await CreateTranscript(row).ReadAllAsync(cancellationToken)).Count(x =>
                x.Role == "user"
            ) >= AuthoringHistoryPolicy.MaximumConversationTurns
        )
            throw new HiringValidationException("hiring.assistance.conversation-full");
        row.InputVersion = criterion.Version;
        row.Scope = request.Scope;
        await AppendTranscriptEntryAsync(
            row,
            "instruction",
            request.Instruction,
            cancellationToken
        );
        await AppendTranscriptEntryAsync(row, "activity", "preparing", cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () =>
                workflow.RunDecisionAsync(
                    row,
                    new(AuthoringReviewDecision.Refine, input),
                    revision.ToDraft(),
                    cancellationToken
                ),
            cancellationToken
        );
        await AppendProposalForReviewAsync(row, cancellationToken);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(criterion.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<CriterionDetail> ApplyProposalAsync(
        string criterionSlug,
        Guid conversationId,
        ApplyCriterionProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(criterionSlug, cancellationToken);
        var criterion = target.Criterion;
        criterion.EnsureVersionMatches(request.ExpectedVersion);
        var row = await GetOwnedConversationForUpdateAsync(
            criterion.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (row.InputVersion != criterion.Version || row.Proposal is null)
            throw new HiringConflictException();
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Accept),
            revision.ToDraft(),
            cancellationToken
        );
        var proposal = row.Proposal ?? throw new HiringConflictException();
        // Draft write, accepted provenance and conversation completion commit atomically.
        var result = await authoring.ApplyProposalAsync(
            target,
            proposal,
            row.Id,
            cancellationToken
        );
        await AppendTranscriptEntryAsync(row, "activity", "applied", cancellationToken);
        row.Status = "applied";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<CriterionConversation> DiscardProposalAsync(
        string criterionSlug,
        Guid conversationId,
        CloseCriterionConversation request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(criterionSlug, cancellationToken);
        var criterion = target.Criterion;
        var row = await GetOwnedConversationForUpdateAsync(
            criterion.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Discard),
            null,
            cancellationToken
        );
        await AppendTranscriptEntryAsync(row, "activity", "discarded", cancellationToken);
        row.Status = "discarded";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(row, criterion.Version, cancellationToken);
    }

    /// <summary>Loads this author's conversation for an exclusive update, checking its expected version and review state.</summary>
    /// <remarks>Requires an open transaction. NOWAIT reports a conflict rather than waiting behind another model turn.</remarks>
    private async Task<CriterionConversationRow> GetOwnedConversationForUpdateAsync(
        Guid criterionId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        CriterionConversationRow row;
        try
        {
            row = await db
                .Conversations.FromSql(
                    $"SELECT * FROM hiring.criterion_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"CriterionId\" = {criterionId} AND \"OwnerId\" = {owner} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new CriterionNotFoundException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new HiringConflictException();
        }

        if (row.Version != expectedConversationVersion || row.Status != expectedStatus)
            throw new HiringConflictException();
        return row;
    }

    private static void ValidateInput(CriterionDraftInput input)
    {
        CriterionContentPolicy.ValidateScale(
            input.RatingScale ?? CriterionRatingScales.Proficiency
        );
        try
        {
            CriterionDraftAgent.CreateMessage(input);
        }
        catch (ArgumentException)
        {
            throw new HiringValidationException("hiring.assistance.input-too-long");
        }
    }

    private static void ValidateInstruction(string instruction, CriterionProposalScope scope)
    {
        if (string.IsNullOrWhiteSpace(instruction) || !Enum.IsDefined(scope))
            throw new HiringValidationException("hiring.assistance.instruction-invalid");
    }

    private static CriterionDraftInput CreateDraftInput(
        CriterionRevisionRow revision,
        string instruction,
        CriterionProposalScope scope
    ) =>
        new(
            revision.Context,
            revision.ToDraft(),
            instruction,
            revision
                .Levels.OrderBy(level => level.Position)
                .Select(level => new RatingScaleLevel(level.Key, level.Label))
                .ToArray(),
            scope
        );

    private CriterionTranscript CreateTranscript(CriterionConversationRow row) =>
        new(db, contexts, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        CriterionConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        CriterionConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        CriterionConversationRow row,
        string instruction,
        Func<Task> run,
        CancellationToken cancellationToken
    )
    {
        var previousCheckpointId = row.CheckpointId;
        try
        {
            await run();
        }
        catch (Exception error)
            when (error is AuthoringUnavailableException or InferenceAllowanceException)
        {
            // Failed inference cannot commit a new context/checkpoint/proposal. Keep its visible
            // failure separately, after rollback, without advancing the previously selected head.
            var transaction = db.Database.CurrentTransaction!;
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            CriterionConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.CriterionId,
                    row.Id,
                    row.Version,
                    cancellationToken,
                    "preparing"
                );
                retained.Deployment = row.Deployment;
                retained.Status = "failed";
                retained.UpdatedAt = clock.GetUtcNow();
            }
            else
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.CriterionId,
                    row.Id,
                    row.Version,
                    cancellationToken
                );
                retained.Version++;
                retained.UpdatedAt = clock.GetUtcNow();
            }

            if (previousCheckpointId is not null)
                await AppendTranscriptEntryAsync(
                    retained,
                    "instruction",
                    instruction,
                    cancellationToken
                );
            await AppendTranscriptEntryAsync(retained, "activity", "failed", cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }
    }

    private Task<long> GetCurrentVersionAsync(Guid id, CancellationToken cancellationToken) =>
        db
            .Criteria.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Version)
            .SingleAsync(cancellationToken);

    private async Task<CriterionConversation> GetConversationDetailAsync(
        CriterionConversationRow row,
        long version,
        CancellationToken cancellationToken
    )
    {
        var messages = await CreateTranscript(row).ReadAllAsync(cancellationToken);
        return new(
            row.Id,
            row.Version,
            row.InputVersion,
            row.Status,
            messages,
            row.Proposal,
            row.Scope,
            version != row.InputVersion
        );
    }
}
