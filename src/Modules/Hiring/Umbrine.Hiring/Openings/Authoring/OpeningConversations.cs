using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Openings.Authoring;

internal sealed class OpeningConversations(
    HiringDbContext db,
    IOpeningAuthoring authoring,
    OpeningSources sources,
    OpeningAuthorization openingAuthorization,
    OpeningTypeAuthorization sourceTypeAuthorization,
    CriterionAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    OpeningWorkflowRunner workflow,
    OpeningProposalApplication application,
    ICriterionDefaults defaults
) : IOpeningConversations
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

    public async Task<OpeningConversation?> GetLatestConversationAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var opening = target.Opening;
        var owner = authorization.CurrentUserId;
        var row = await db
            .OpeningConversations.AsNoTracking()
            .Where(x =>
                x.OpeningId == opening.Id
                && x.OwnerId == owner
                && x.WorkflowVersion == OpeningAuthoringWorkflow.CheckpointVersion
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, opening.Version, cancellationToken);
    }

    public async Task<OpeningConversation> GenerateProposalAsync(
        string slug,
        GenerateOpeningProposal request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var opening = target.Opening;
        opening.EnsureVersionMatches(request.ExpectedVersion);
        if (target.Detail.SourceVersion != request.ExpectedSourceVersion)
            throw new HiringConflictException();
        var input = await CreateDraftInputAsync(
            target.Detail,
            request.Instruction,
            null,
            cancellationToken
        );
        // Validate size/scale before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new OpeningConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            OpeningId = opening.Id,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = opening.Version,
            SourceVersion = target.Detail.SourceVersion,
            ContextSourceVersion = target.Detail.SourceVersion,
            WorkflowVersion = OpeningAuthoringWorkflow.CheckpointVersion,
            Model = OpeningDraftAgent.DefaultModel,
            RatingScale = input.RatingScale!.ToList(),
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.OpeningConversations.Add(row);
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
            opening.Id,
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
        await AppendProposalForReviewAsync(row, input, cancellationToken);
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(opening.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningConversation> RefineProposalAsync(
        string slug,
        Guid conversationId,
        RefineOpeningProposal request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var opening = target.Opening;
        opening.EnsureVersionMatches(request.ExpectedVersion);
        if (target.Detail.SourceVersion != request.ExpectedSourceVersion)
            throw new HiringConflictException();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            opening.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );

        // The client saw the current sources, but earlier turns, the previous proposal and its catalogue
        // observations were built from the context fingerprint; only an unchanged snapshot resumes them.
        var retained = AuthoringRefinementContext.Select(
            row.ContextSourceVersion,
            target.Detail.SourceVersion,
            row.Proposal
        );
        var input = await CreateDraftInputAsync(
            target.Detail,
            request.Instruction,
            retained.PreviousProposal,
            cancellationToken
        );
        ValidateInput(input);
        if (
            (await CreateTranscript(row).ReadAllAsync(cancellationToken)).Count(x =>
                x.Role == "user"
            ) >= AuthoringHistoryPolicy.MaximumConversationTurns
        )
            throw new HiringValidationException("hiring.assistance.conversation-full");
        row.InputVersion = opening.Version;
        row.SourceVersion = target.Detail.SourceVersion;
        row.ContextSourceVersion = target.Detail.SourceVersion;
        row.RatingScale = input.RatingScale!.ToList();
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
        await AppendProposalForReviewAsync(row, input, cancellationToken);
        row.Status = "review";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(opening.Id, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningDetail> ApplyProposalAsync(
        string slug,
        Guid conversationId,
        ApplyOpeningProposal request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var opening = target.Opening;
        opening.EnsureVersionMatches(request.ExpectedVersion);
        var row = await GetOwnedConversationForUpdateAsync(
            opening.Id,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        if (row.InputVersion != opening.Version || row.Proposal is null)
            throw new HiringConflictException();
        if (row.Status != "review")
            throw new HiringConflictException();
        await sources.LockAsync([target.Opening.ToDraft()], cancellationToken);
        target = await authoring.GetTargetAsync(slug, cancellationToken);
        if (target.Detail.SourceVersion != row.SourceVersion)
            throw new HiringConflictException();
        var reviewed = (await CreateTranscript(row).ReadAllAsync(cancellationToken))
            .LastOrDefault(x => x.Proposal is not null)
            ?.Source
            ?? throw new HiringConflictException();
        var applied = await application.ApplyAsync(target, row, reviewed, cancellationToken);
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Accept),
            cancellationToken
        );
        row.Proposal = applied.Proposal;
        row.InputVersion = opening.Version;

        // The adopted proposal is current, but the working history keeps the pre-Apply context fingerprint:
        // when Apply changed the sources, the next refinement starts from the current Opening only.
        row.SourceVersion = applied.Opening.SourceVersion;
        await AppendTranscriptEntryAsync(row, "activity", "applied", cancellationToken);
        await EnsureCanUseAssistanceAsync(cancellationToken);
        row.Status = "applied";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return applied.Opening;
    }

    public async Task<OpeningConversation> DiscardProposalAsync(
        string slug,
        Guid conversationId,
        CloseOpeningConversation request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanUseAssistanceAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(slug, cancellationToken);
        var opening = target.Opening;
        var row = await GetOwnedConversationForUpdateAsync(
            opening.Id,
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
        return await GetConversationDetailAsync(row, opening.Version, cancellationToken);
    }

    /// <summary>Loads this author's conversation for an exclusive update, checking its expected version and review state.</summary>
    /// <remarks>Requires an open transaction. NOWAIT reports a conflict rather than waiting behind another model turn.</remarks>
    private async Task<OpeningConversationRow> GetOwnedConversationForUpdateAsync(
        Guid openingId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string? expectedStatus = null
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        OpeningConversationRow row;
        try
        {
            row = await db
                .OpeningConversations.FromSqlInterpolated(
                    $"SELECT * FROM hiring.opening_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"OpeningId\" = {openingId} AND \"OwnerId\" = {owner} AND \"WorkflowVersion\" = {OpeningAuthoringWorkflow.CheckpointVersion} FOR UPDATE NOWAIT"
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
        await openingAuthorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        await sourceTypeAuthorization.EnsureCanViewOpeningTypesAsync(cancellationToken);
    }

    private static void ValidateInput(OpeningDraftInput input)
    {
        try
        {
            OpeningDraftAgent.CreateMessage(input);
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

    private async Task<OpeningDraftInput> CreateDraftInputAsync(
        OpeningDetail detail,
        string instruction,
        OpeningProposal? previous,
        CancellationToken cancellationToken
    ) =>
        new(
            detail.Draft,
            detail.Source,
            instruction,
            previous,
            (await defaults.GetAsync(cancellationToken)).Levels
        );

    private OpeningTranscript CreateTranscript(OpeningConversationRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        OpeningConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        OpeningConversationRow row,
        OpeningDraftInput input,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        // Review shows the rubric adoption keeps, including this Opening's saved revision selections.
        var source = proposal.Scope is { } scope
            ? await sources.ResolveProposalAsync(
                new OpeningScopeReferences(row.Catalogue, row.TypeCatalogue),
                scope,
                input.CurrentDraft.Requirements,
                cancellationToken
            )
            : input.Source;
        await CreateTranscript(row)
            .AppendAsync(
                "proposal",
                "proposal",
                proposal,
                clock.GetUtcNow(),
                cancellationToken,
                source
            );
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        OpeningConversationRow row,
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
            OpeningConversationRow retained;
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
            await SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }
    }

    private Task<long> GetCurrentVersionAsync(Guid id, CancellationToken cancellationToken) =>
        db
            .Openings.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Version)
            .SingleAsync(cancellationToken);

    private async Task<OpeningConversation> GetConversationDetailAsync(
        OpeningConversationRow row,
        long version,
        CancellationToken cancellationToken
    )
    {
        var messages = await CreateTranscript(row).ReadAllAsync(cancellationToken);
        var opening = await db
            .Openings.AsNoTracking()
            .SingleAsync(x => x.Id == row.OpeningId, cancellationToken);
        var source = await sources.ResolveAsync(opening.ToDraft(), cancellationToken);
        return new(
            row.Id,
            row.Version,
            row.InputVersion,
            row.SourceVersion,
            row.Status,
            messages,
            row.Proposal,
            version != row.InputVersion || OpeningSources.Version(source) != row.SourceVersion,
            messages.LastOrDefault(x => x.Proposal is not null)?.Source
        );
    }
}
