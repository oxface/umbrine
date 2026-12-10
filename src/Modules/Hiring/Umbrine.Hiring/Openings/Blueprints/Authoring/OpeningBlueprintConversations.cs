using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Openings.Blueprints.Authoring;

internal sealed class OpeningBlueprintConversations(
    HiringDbContext db,
    IOpeningBlueprintAuthoring authoring,
    OpeningBlueprintAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    OpeningSources sources,
    OpeningBlueprintWorkflowRunner workflow
) : IOpeningBlueprintConversations
{
    public async Task<OpeningBlueprintAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<OpeningBlueprintConversation?> GetLatestConversationAsync(
        string openingSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(openingSlug, cancellationToken);
        var version = target.Version;
        var owner = authorization.CurrentUserId;
        var row = await db
            .OpeningBlueprintConversations.AsNoTracking()
            .Where(x =>
                x.OpeningId == target.OpeningId
                && x.OwnerId == owner
                && x.WorkflowVersion == OpeningBlueprintWorkflow.CheckpointVersion
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, version, cancellationToken);
    }

    public async Task<OpeningBlueprintConversation> GenerateProposalAsync(
        string openingSlug,
        GenerateOpeningBlueprintProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Instruction))
            request = request with
            {
                Instruction =
                    "Draft an interview blueprint using the saved Opening, current plan and Background notes.",
            };
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(openingSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        var input = CreateDraftInput(target, request.Instruction);
        // Validate packed input before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new OpeningBlueprintConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            OpeningId = target.OpeningId,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = version,
            InputSourceVersion = target.SourceVersion,
            WorkflowVersion = OpeningBlueprintWorkflow.CheckpointVersion,
            Model = OpeningBlueprintDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.OpeningBlueprintConversations.Add(row);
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
            target.OpeningId,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () => workflow.StartAsync(row, input, cancellationToken),
            cancellationToken
        );
        row.Status = "review";
        await AppendProposalForReviewAsync(row, cancellationToken);
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(target.OpeningId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningBlueprintConversation> RefineProposalAsync(
        string openingSlug,
        Guid conversationId,
        RefineOpeningBlueprintProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        var target = await authoring.GetTargetAsync(openingSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        var input = CreateDraftInput(target, request.Instruction);
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            target.OpeningId,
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

        // The current target was resolved through the authorized source services; earlier turns
        // may hold rubric text the author can no longer read, so only an unchanged snapshot resumes.
        var retained = AuthoringRefinementContext.Select(
            row.InputSourceVersion,
            target.SourceVersion,
            row.Proposal
        );
        input = input with { PreviousProposal = retained.PreviousProposal };
        row.InputVersion = version;
        row.InputSourceVersion = target.SourceVersion;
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
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(target.OpeningId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningBlueprintDetail> ApplyProposalAsync(
        string openingSlug,
        Guid conversationId,
        ApplyOpeningBlueprintProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await OpeningsQueries.LockAsync(db, openingSlug, cancellationToken);
        var target = await authoring.GetTargetAsync(openingSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        var row = await GetOwnedConversationForUpdateAsync(
            target.OpeningId,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (row.InputVersion != version || row.Proposal is null)
            throw new HiringConflictException();
        await sources.LockAsync([target.Opening.Draft], cancellationToken);
        target = await authoring.GetTargetAsync(openingSlug, cancellationToken);
        if (row.InputSourceVersion != target.SourceVersion)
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

    public async Task<OpeningBlueprintConversation> DiscardProposalAsync(
        string openingSlug,
        Guid conversationId,
        CloseOpeningBlueprintConversation request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(openingSlug, cancellationToken);
        var version = target.Version;
        var row = await GetOwnedConversationForUpdateAsync(
            target.OpeningId,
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
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(row, version, cancellationToken);
    }

    /// <summary>Loads this author's conversation for an exclusive update, checking its expected version and review state.</summary>
    /// <remarks>Requires an open transaction. NOWAIT reports a conflict rather than waiting behind another model turn.</remarks>
    private async Task<OpeningBlueprintConversationRow> GetOwnedConversationForUpdateAsync(
        Guid openingId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        OpeningBlueprintConversationRow row;
        try
        {
            row = await db
                .OpeningBlueprintConversations.FromSqlInterpolated(
                    $"SELECT * FROM hiring.opening_blueprint_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"OpeningId\" = {openingId} AND \"OwnerId\" = {owner} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new OpeningNotFoundException();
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

    private static void ValidateInput(OpeningBlueprintDraftInput input)
    {
        try
        {
            OpeningBlueprintDraftAgent.CreateMessage(input);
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

    private static OpeningBlueprintDraftInput CreateDraftInput(
        OpeningBlueprintTarget target,
        string instruction
    ) => new(target.Context, target.Opening, target.Content, instruction);

    private OpeningBlueprintTranscript CreateTranscript(OpeningBlueprintConversationRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        OpeningBlueprintConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        OpeningBlueprintConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        OpeningBlueprintConversationRow row,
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
            await authorization.EnsureCanMaintainAsync(cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            OpeningBlueprintConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.OpeningId,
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
                    row.OpeningId,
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

    private async Task<long> GetCurrentVersionAsync(Guid id, CancellationToken cancellationToken) =>
        await db
            .OpeningBlueprints.AsNoTracking()
            .Where(x => x.OpeningId == id)
            .Select(x => (long?)x.Version)
            .SingleOrDefaultAsync(cancellationToken)
        ?? 0;

    private async Task<string> GetCurrentSourceVersionAsync(
        Guid openingId,
        CancellationToken cancellationToken
    )
    {
        var opening = await db
            .Openings.AsNoTracking()
            .SingleAsync(x => x.Id == openingId, cancellationToken);
        var source = await sources.ResolveAsync(opening.ToDraft(), cancellationToken);
        return OpeningBlueprintQueries.SourceVersion(
            new(
                opening.UrlSlug,
                opening.Version,
                opening.ToDraft(),
                OpeningSources.Version(source),
                source
            )
        );
    }

    private async Task<OpeningBlueprintConversation> GetConversationDetailAsync(
        OpeningBlueprintConversationRow row,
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
            version != row.InputVersion
                || row.InputSourceVersion
                    != await GetCurrentSourceVersionAsync(row.OpeningId, cancellationToken)
        );
    }
}
