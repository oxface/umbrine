using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Considerations.Briefs.Authoring;

internal sealed class CandidateBriefConversations(
    HiringDbContext db,
    ICandidateBriefAuthoring authoring,
    CandidateBriefAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    OpeningSources sources,
    CandidateBriefWorkflowRunner workflow
) : ICandidateBriefConversations
{
    public async Task<CandidateBriefAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<CandidateBriefConversation?> GetLatestConversationAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        var version = target.Version;
        var owner = authorization.CurrentUserId;
        var row = await db
            .CandidateBriefConversations.AsNoTracking()
            .Where(x =>
                x.ConsiderationId == target.ConsiderationId
                && x.OwnerId == owner
                && x.WorkflowVersion == CandidateBriefWorkflow.CheckpointVersion
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, version, cancellationToken);
    }

    public async Task<CandidateBriefConversation> GenerateProposalAsync(
        string considerationSlug,
        GenerateCandidateBriefProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Instruction))
            request = request with
            {
                Instruction =
                    "Draft a candidate brief from the saved CV and screening notes against this Opening. Highlight claims and gaps to verify without assessing ability.",
            };
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        var input = CreateDraftInput(target, request.Instruction);
        // Validate packed input before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new CandidateBriefConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            ConsiderationId = target.ConsiderationId,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = version,
            InputSourceVersion = target.SourceVersion,
            WorkflowVersion = CandidateBriefWorkflow.CheckpointVersion,
            Model = CandidateBriefDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.CandidateBriefConversations.Add(row);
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
            target.ConsiderationId,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () => workflow.StartAsync(row, input, cancellationToken),
            cancellationToken
        );
        row.Status = "review";
        await AppendProposalForReviewAsync(row, cancellationToken);
        await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(target.ConsiderationId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<CandidateBriefConversation> RefineProposalAsync(
        string considerationSlug,
        Guid conversationId,
        RefineCandidateBriefProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        var target = await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        var input = CreateDraftInput(target, request.Instruction);
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            target.ConsiderationId,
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
        await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(target.ConsiderationId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<CandidateBriefDetail> ApplyProposalAsync(
        string considerationSlug,
        Guid conversationId,
        ApplyCandidateBriefProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        await ConsiderationQueries.LockContextAsync(db, considerationSlug, cancellationToken);
        var target = await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        var row = await GetOwnedConversationForUpdateAsync(
            target.ConsiderationId,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (row.InputVersion != version || row.Proposal is null)
            throw new HiringConflictException();
        await OpeningsQueries.LockAsync(db, target.Opening.Slug, cancellationToken);
        await sources.LockAsync([target.Opening.Draft], cancellationToken);
        target = await authoring.GetTargetAsync(considerationSlug, cancellationToken);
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

    public async Task<CandidateBriefConversation> DiscardProposalAsync(
        string considerationSlug,
        Guid conversationId,
        CloseCandidateBriefConversation request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(considerationSlug, cancellationToken);
        var version = target.Version;
        var row = await GetOwnedConversationForUpdateAsync(
            target.ConsiderationId,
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
    private async Task<CandidateBriefConversationRow> GetOwnedConversationForUpdateAsync(
        Guid considerationId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        CandidateBriefConversationRow row;
        try
        {
            row = await db
                .CandidateBriefConversations.FromSqlInterpolated(
                    $"SELECT * FROM hiring.candidate_brief_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"ConsiderationId\" = {considerationId} AND \"OwnerId\" = {owner} AND \"WorkflowVersion\" = {CandidateBriefWorkflow.CheckpointVersion} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new ConsiderationNotFoundException();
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

    private static void ValidateInput(CandidateBriefDraftInput input)
    {
        try
        {
            CandidateBriefDraftAgent.CreateMessage(input);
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

    private static CandidateBriefDraftInput CreateDraftInput(
        CandidateBriefTarget target,
        string instruction
    ) =>
        new(
            target.Candidate.Profile.Name,
            target.Sources,
            target.Opening,
            target.Content,
            instruction
        );

    private CandidateBriefTranscript CreateTranscript(CandidateBriefConversationRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        CandidateBriefConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        CandidateBriefConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        CandidateBriefConversationRow row,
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
            await GetCurrentTargetAsync(row.ConsiderationId, cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            CandidateBriefConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.ConsiderationId,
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
                    row.ConsiderationId,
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

    private async Task<CandidateBriefTarget> GetCurrentTargetAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var slug = await db
            .Considerations.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Slug)
            .SingleAsync(cancellationToken);
        return await authoring.GetTargetAsync(slug, cancellationToken);
    }

    private async Task<long> GetCurrentVersionAsync(Guid id, CancellationToken cancellationToken) =>
        (await GetCurrentTargetAsync(id, cancellationToken)).Version;

    private async Task<string> GetCurrentSourceVersionAsync(
        Guid id,
        CancellationToken cancellationToken
    ) => (await GetCurrentTargetAsync(id, cancellationToken)).SourceVersion;

    private async Task<CandidateBriefConversation> GetConversationDetailAsync(
        CandidateBriefConversationRow row,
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
                    != await GetCurrentSourceVersionAsync(row.ConsiderationId, cancellationToken)
        );
    }
}
