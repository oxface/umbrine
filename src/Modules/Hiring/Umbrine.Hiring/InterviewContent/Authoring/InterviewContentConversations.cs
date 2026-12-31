using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.InterviewContent.Authoring;

internal sealed class InterviewContentConversations(
    HiringDbContext db,
    IInterviewContentAuthoring authoring,
    InterviewContentAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    InterviewContentSources sources,
    InterviewContentLibraryContext library,
    InterviewContentLibraryLocks libraryLocks,
    IInterviewMethods methods,
    InterviewContentWorkflowRunner workflow
) : IInterviewContentConversations
{
    public async Task<InterviewContentAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<InterviewContentConversation?> GetLatestConversationAsync(
        string itemSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(itemSlug, cancellationToken);
        var item = target.Item;
        var owner = authorization.CurrentUserId;
        var row = await db
            .InterviewContentConversations.AsNoTracking()
            .Where(x => x.ItemId == item.Id && x.OwnerId == owner)
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, item.Version, cancellationToken);
    }

    public async Task<InterviewContentConversation> GenerateProposalAsync(
        string itemSlug,
        GenerateInterviewContentProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Instruction))
            request = request with
            {
                Instruction =
                    "Draft this interview item from its saved content, Background notes and linked criterion rubrics. Use the library context to avoid equivalent questions and respect personal exclusions.",
            };
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(itemSlug, cancellationToken);
        var item = target.Item;
        item.EnsureVersionMatches(request.ExpectedVersion);
        item.EnsureActive();
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        var input = await CreateDraftInputAsync(revision, request.Instruction, cancellationToken);
        // Validate size/scale before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new InterviewContentConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            ItemId = item.Id,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = item.Version,
            InputSourceVersion = InterviewContentLibraryContext.Version(
                input.Criteria,
                input.Library!
            ),
            WorkflowVersion = InterviewContentAuthoringWorkflow.CheckpointVersion,
            Model = InterviewContentDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.InterviewContentConversations.Add(row);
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
            item.Id,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () => workflow.StartAsync(row, input, cancellationToken),
            cancellationToken
        );
        row.Status = "review";
        await AppendProposalForReviewAsync(row, cancellationToken);
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(item.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewContentConversation> RefineProposalAsync(
        string itemSlug,
        Guid conversationId,
        RefineInterviewContentProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        var target = await authoring.GetTargetAsync(itemSlug, cancellationToken);
        var item = target.Item;
        item.EnsureVersionMatches(request.ExpectedVersion);
        item.EnsureActive();
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        var input = await CreateDraftInputAsync(revision, request.Instruction, cancellationToken);
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            item.Id,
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

        // Earlier turns may carry an unlinked rubric or library text, so only an unchanged snapshot resumes.
        var sourceVersion = InterviewContentLibraryContext.Version(input.Criteria, input.Library!);
        var retained = AuthoringRefinementContext.Select(
            row.InputSourceVersion,
            sourceVersion,
            row.Proposal
        );
        row.InputVersion = item.Version;
        row.InputSourceVersion = sourceVersion;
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
                retained.ResumesWorkingHistory
                    ? workflow.RunDecisionAsync(
                        row,
                        new(AuthoringReviewDecision.Refine, input),
                        cancellationToken
                    )
                    : workflow.StartAsync(row, input, cancellationToken),
            cancellationToken
        );
        await AppendProposalForReviewAsync(row, cancellationToken);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(item.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewContentDetail> ApplyProposalAsync(
        string itemSlug,
        Guid conversationId,
        ApplyInterviewContentProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(itemSlug, cancellationToken);
        var item = target.Item;
        item.EnsureVersionMatches(request.ExpectedVersion);
        var row = await GetOwnedConversationForUpdateAsync(
            item.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (row.InputVersion != item.Version || row.Proposal is null)
            throw new HiringConflictException();
        item.EnsureActive();
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        await sources.LockAsync(revision.ToDraft(), cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var selected = await sources.ResolveAsync(revision.ToDraft(), cancellationToken);
        var currentLibrary = await library.ReadAsync(selected, item.Id, cancellationToken);
        if (
            row.InputSourceVersion
            != InterviewContentLibraryContext.Version(selected, currentLibrary)
        )
            throw new HiringConflictException();
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Accept),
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

    public async Task<InterviewContentConversation> DiscardProposalAsync(
        string itemSlug,
        Guid conversationId,
        CloseInterviewContentConversation request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(itemSlug, cancellationToken);
        var item = target.Item;
        var row = await GetOwnedConversationForUpdateAsync(
            item.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        await libraryLocks.LockAsync(cancellationToken);
        if (row.Proposal is { } rejected)
            db.InterviewContentExclusions.Add(
                InterviewContentExclusionRow.Create(
                    db.RequiredOrganization,
                    authorization.CurrentUserId,
                    null,
                    rejected,
                    request.Reason,
                    clock.GetUtcNow()
                )
            );
        // Discard closes the application review; it does not advance its retained checkpoint.
        // Source changes, workflow deployments or provider availability must not prevent cancellation.
        await AppendTranscriptEntryAsync(row, "activity", "discarded", cancellationToken);
        row.Status = "discarded";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(row, item.Version, cancellationToken);
    }

    /// <summary>Loads this author's conversation for an exclusive update, checking its expected version and review state.</summary>
    /// <remarks>Requires an open transaction. NOWAIT reports a conflict rather than waiting behind another model turn.</remarks>
    private async Task<InterviewContentConversationRow> GetOwnedConversationForUpdateAsync(
        Guid itemId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        InterviewContentConversationRow row;
        try
        {
            row = await db
                .InterviewContentConversations.FromSqlInterpolated(
                    $"SELECT * FROM hiring.interview_content_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"ItemId\" = {itemId} AND \"OwnerId\" = {owner} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new InterviewContentNotFoundException();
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

    private static void ValidateInput(InterviewContentDraftInput input)
    {
        try
        {
            InterviewContentDraftAgent.CreateMessage(input);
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

    private async Task<InterviewContentDraftInput> CreateDraftInputAsync(
        InterviewContentRevisionRow revision,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        var selected = await sources.ResolveAsync(revision.ToDraft(), cancellationToken);
        if (selected.Length == 0)
            throw new HiringValidationException("hiring.content.criteria-required");
        InterviewContentSources.EnsureValidGuidance(selected);
        return new InterviewContentDraftInput(
            revision.Context,
            revision.Kind,
            revision.ToProposal(),
            selected,
            instruction,
            await library.ReadAsync(selected, revision.ItemId, cancellationToken)
        )
        {
            Method = await methods.GetContextAsync(cancellationToken),
        };
    }

    private InterviewContentTranscript CreateTranscript(InterviewContentConversationRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        InterviewContentConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        InterviewContentConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        InterviewContentConversationRow row,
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
            await authorization.EnsureCanMaintainContentAsync(cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            InterviewContentConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.ItemId,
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
                    row.ItemId,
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
            .InterviewContent.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Version)
            .SingleAsync(cancellationToken);

    private async Task<string> GetCurrentSourceVersionAsync(
        Guid itemId,
        CancellationToken cancellationToken
    )
    {
        var content = await db
            .InterviewContentRevisions.AsNoTracking()
            .Where(row =>
                row.ItemId == itemId
                && row.Number
                    == db.InterviewContent.Where(item => item.Id == itemId)
                        .Select(item => item.DraftNumber ?? item.PublishedNumber)
                        .Single()
            )
            .SingleAsync(cancellationToken);
        var selected = await sources.ResolveAsync(content.ToDraft(), cancellationToken);
        return InterviewContentLibraryContext.Version(
            selected,
            await library.ReadAsync(selected, itemId, cancellationToken)
        );
    }

    private async Task<InterviewContentConversation> GetConversationDetailAsync(
        InterviewContentConversationRow row,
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
            row.Status == "review"
                && (version != row.InputVersion || await IsSourceStaleAsync(row, cancellationToken))
        );
    }

    // Reading retained work and acknowledging closure must not require admitting a new model
    // request. An oversized library prevents fresh inference and Apply, but the open review is
    // still readable as stale and can be discarded.
    private async Task<bool> IsSourceStaleAsync(
        InterviewContentConversationRow row,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return row.InputSourceVersion
                != await GetCurrentSourceVersionAsync(row.ItemId, cancellationToken);
        }
        catch (HiringValidationException error)
            when (error.Code == "hiring.assistance.input-too-long")
        {
            return true;
        }
    }
}
