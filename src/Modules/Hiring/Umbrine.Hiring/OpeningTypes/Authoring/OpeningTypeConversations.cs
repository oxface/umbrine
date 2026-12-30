using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

internal sealed class OpeningTypeConversations(
    HiringDbContext db,
    IDbContextFactory<HiringDbContext> contexts,
    IOpeningTypeAuthoring authoring,
    OpeningTypeAuthorization openingTypeAuthorization,
    ICriterionDefaults defaults,
    OpeningTypeProposalApplication application,
    CriterionAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    OpeningTypeWorkflowRunner workflow
) : IOpeningTypeConversations
{
    public async Task<CriterionAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<OpeningTypeConversation?> GetLatestConversationAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var type = target.OpeningType;
        var owner = authorization.CurrentUserId;
        var row = await db
            .OpeningTypeConversations.AsNoTracking()
            .Where(x =>
                x.OpeningTypeId == type.Id
                && x.OwnerId == owner
                && x.WorkflowVersion == OpeningTypeAuthoringWorkflow.CheckpointVersion
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, type.Version, cancellationToken);
    }

    public async Task<OpeningTypeConversation> GenerateProposalAsync(
        string slug,
        GenerateOpeningTypeProposal request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var type = target.OpeningType;
        type.EnsureVersionMatches(request.ExpectedVersion);
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        var input = await CreateDraftInputAsync(
            revision,
            request.Instruction,
            null,
            cancellationToken
        );
        // Validate size/scale before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new OpeningTypeConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            OpeningTypeId = type.Id,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = type.Version,
            WorkflowVersion = OpeningTypeAuthoringWorkflow.CheckpointVersion,
            Model = OpeningTypeDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.OpeningTypeConversations.Add(row);
            await SaveChangesAsync(cancellationToken);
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
            type.Id,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () => workflow.StartAsync(row, input, cancellationToken),
            cancellationToken
        );
        row.Status = "review";
        await AppendProposalForReviewAsync(row, cancellationToken);
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(type.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningTypeConversation> RefineProposalAsync(
        string slug,
        Guid conversationId,
        RefineOpeningTypeProposal request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var type = target.OpeningType;
        type.EnsureVersionMatches(request.ExpectedVersion);
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            type.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        var previous = row.Proposal;
        var input = await CreateDraftInputAsync(
            revision,
            request.Instruction,
            previous,
            cancellationToken
        );
        ValidateInput(input);
        if (
            (await CreateTranscript(row).ReadAllAsync(cancellationToken)).Count(x =>
                x.Role == "user"
            ) >= AuthoringHistoryPolicy.MaximumConversationTurns
        )
            throw new HiringValidationException("hiring.assistance.conversation-full");
        row.InputVersion = type.Version;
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
                    cancellationToken
                ),
            cancellationToken
        );
        await AppendProposalForReviewAsync(row, cancellationToken);
        row.Status = "review";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(type.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningTypeDetail> ApplyProposalAsync(
        string slug,
        Guid conversationId,
        ApplyOpeningTypeProposal request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var type = target.OpeningType;
        type.EnsureVersionMatches(request.ExpectedVersion);
        var row = await GetOwnedConversationForUpdateAsync(
            type.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (row.InputVersion != type.Version || row.Proposal is null)
            throw new HiringConflictException();
        if (row.Status != "review")
            throw new HiringConflictException();
        var applied = await application.ApplyAsync(target, row, cancellationToken);
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Accept),
            cancellationToken
        );
        row.Proposal = applied.Proposal;
        row.InputVersion = type.Version;
        await AppendTranscriptEntryAsync(row, "activity", "applied", cancellationToken);
        await EnsureCanUseAssistanceAsync(cancellationToken);
        row.Status = "applied";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return applied.OpeningType;
    }

    public async Task<OpeningTypeConversation> DiscardProposalAsync(
        string slug,
        Guid conversationId,
        CloseOpeningTypeConversation request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var type = target.OpeningType;
        var row = await GetOwnedConversationForUpdateAsync(
            type.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Discard),
            cancellationToken
        );
        await AppendTranscriptEntryAsync(row, "activity", "discarded", cancellationToken);
        row.Status = "discarded";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(row, type.Version, cancellationToken);
    }

    /// <summary>Loads this author's conversation for an exclusive update, checking its expected version and review state.</summary>
    /// <remarks>Requires an open transaction. NOWAIT reports a conflict rather than waiting behind another model turn.</remarks>
    private async Task<OpeningTypeConversationRow> GetOwnedConversationForUpdateAsync(
        Guid openingTypeId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string? expectedStatus = null
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        OpeningTypeConversationRow row;
        try
        {
            row = await db
                .OpeningTypeConversations.FromSql(
                    $"SELECT * FROM hiring.opening_type_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"OpeningTypeId\" = {openingTypeId} AND \"OwnerId\" = {owner} AND \"WorkflowVersion\" = {OpeningTypeAuthoringWorkflow.CheckpointVersion} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new OpeningTypeNotFoundException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new HiringConflictException();
        }

        if (
            row.Version != expectedConversationVersion
            || (
                expectedStatus is { } status
                    ? row.Status != status
                    : row.Status is not ("review" or "applied")
            )
        )
            throw new HiringConflictException();
        return row;
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
    }

    private async Task EnsureCanUseAssistanceAsync(CancellationToken cancellationToken)
    {
        await openingTypeAuthorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
    }

    private static void ValidateInput(OpeningTypeDraftInput input)
    {
        try
        {
            OpeningTypeDraftAgent.CreateMessage(input);
        }
        catch (ArgumentException)
        {
            throw new HiringValidationException("hiring.assistance.input-too-long");
        }
    }

    private static void ValidateInstruction(string instruction)
    {
        if (string.IsNullOrWhiteSpace(instruction))
            throw new HiringValidationException("hiring.assistance.instruction-invalid");
    }

    private async Task<OpeningTypeDraftInput> CreateDraftInputAsync(
        OpeningTypeRevisionRow revision,
        string instruction,
        OpeningTypeProposal? previous,
        CancellationToken cancellationToken
    ) =>
        new(
            revision.ToDraft(),
            instruction,
            (await defaults.GetAsync(cancellationToken)).Levels,
            previous
        );

    private OpeningTypeTranscript CreateTranscript(OpeningTypeConversationRow row) =>
        new(db, contexts, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        OpeningTypeConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        OpeningTypeConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        OpeningTypeConversationRow row,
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
            await EnsureCanUseAssistanceAsync(cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            OpeningTypeConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.OpeningTypeId,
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
                    row.OpeningTypeId,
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
            await SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }
    }

    private Task<long> GetCurrentVersionAsync(Guid id, CancellationToken cancellationToken) =>
        db
            .OpeningTypes.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Version)
            .SingleAsync(cancellationToken);

    private async Task<OpeningTypeConversation> GetConversationDetailAsync(
        OpeningTypeConversationRow row,
        long version,
        CancellationToken cancellationToken
    )
    {
        var messages = await CreateTranscript(row).ReadAllAsync(cancellationToken);
        var proposal = row.Proposal;
        var changes = new List<OpeningTypeCriterionChange>();
        if (row.Status == "review" && proposal is not null)
        {
            var references = new ObservedCriterionReferences(row.Catalogue);
            foreach (
                var item in proposal.Criteria.Where(x =>
                    x.Action == CriterionSuggestionAction.Revise
                )
            )
            {
                // Use the exact observed content, never model-supplied claims about the old rubric.
                var source = references.GetObservedRevision(
                    item.CriterionSlug!,
                    item.Revision!.Value
                );
                var usage = source.IsPublished
                    ? 0
                    : await db
                        .OpeningTypeCriteria.AsNoTracking()
                        .Where(x =>
                            x.CriterionSlug == item.CriterionSlug
                            && x.CriterionRevision == item.Revision
                            && x.OpeningTypeId != row.OpeningTypeId
                        )
                        .Select(x => x.OpeningTypeId)
                        .Distinct()
                        .CountAsync(cancellationToken);
                changes.Add(new(item.Key, source.Content, usage));
            }
        }

        return new(
            row.Id,
            row.Version,
            row.InputVersion,
            row.Status,
            messages,
            proposal,
            version != row.InputVersion,
            changes
        );
    }
}
