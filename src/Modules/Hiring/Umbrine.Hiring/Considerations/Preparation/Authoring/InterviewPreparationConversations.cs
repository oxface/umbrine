using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations.Preparation.Authoring.Tools;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Considerations.Preparation.Authoring;

internal sealed class InterviewPreparationConversations(
    HiringDbContext db,
    IInterviewPreparationAuthoring authoring,
    CandidateAuthorization authorization,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    IInterviewMethods methods,
    InterviewPreparationWorkflowRunner workflow
) : IInterviewPreparationConversations
{
    public async Task<InterviewPreparationAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<InterviewPreparationConversation?> GetLatestConversationAsync(
        string considerationSlug,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(
            considerationSlug,
            cancellationToken,
            activityKey
        );
        var owner = authorization.CurrentUserId;
        var row = await db
            .InterviewPreparationConversations.AsNoTracking()
            .Where(x =>
                x.ConsiderationId == target.ConsiderationId
                && x.ActivityKey == activityKey
                && x.OwnerId == owner
                && x.WorkflowVersion == InterviewPreparationWorkflow.CheckpointVersion
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, target, cancellationToken);
    }

    public async Task<InterviewPreparationConversation> GenerateProposalAsync(
        string considerationSlug,
        GenerateInterviewPreparationProposal request,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Instruction))
            request = request with
            {
                Instruction =
                    "Prepare this candidate interview from the saved blueprint, Opening scope, candidate context and eligible library. Assign suitable participants, select planned material and optional backups, and explain gaps without assessing ability.",
            };
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(
            considerationSlug,
            cancellationToken,
            activityKey
        );
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        PreparationProposalRules.ValidateParticipants(request.ParticipantIds, target);
        var input = await CreateDraftInputAsync(
            target,
            request.Instruction,
            request.ParticipantIds,
            cancellationToken
        );
        // Validate packed input before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new InterviewPreparationConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            ConsiderationId = target.ConsiderationId,
            ActivityKey = activityKey,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = version,
            ParticipantIds = request.ParticipantIds.ToArray(),
            InputSourceVersion = target.SourceVersion,
            WorkflowVersion = InterviewPreparationWorkflow.CheckpointVersion,
            Model = InterviewPreparationDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.InterviewPreparationConversations.Add(row);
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
            activityKey,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await authoring.GetTargetAsync(considerationSlug, cancellationToken, activityKey);
        await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () =>
                workflow.StartAsync(
                    row,
                    input,
                    CreateCatalogue(target, request.ParticipantIds),
                    cancellationToken
                ),
            cancellationToken
        );
        row.Status = "review";
        await AppendProposalForReviewAsync(row, cancellationToken);
        await authoring.GetTargetAsync(considerationSlug, cancellationToken, activityKey);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentTargetAsync(target.ConsiderationId, activityKey, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewPreparationConversation> RefineProposalAsync(
        string considerationSlug,
        Guid conversationId,
        RefineInterviewPreparationProposal request,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        var target = await authoring.GetTargetAsync(
            considerationSlug,
            cancellationToken,
            activityKey
        );
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        PreparationProposalRules.ValidateParticipants(request.ParticipantIds, target);
        var input = await CreateDraftInputAsync(
            target,
            request.Instruction,
            request.ParticipantIds,
            cancellationToken
        );
        ValidateInput(input);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            target.ConsiderationId,
            activityKey,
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
        row.ParticipantIds = request.ParticipantIds.ToArray();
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
        var catalogue = CreateCatalogue(target, request.ParticipantIds);
        await RunProposalAsync(
            row,
            request.Instruction,
            () =>
                retained.ResumesWorkingHistory
                    ? workflow.RunDecisionAsync(
                        row,
                        new(AuthoringReviewDecision.Refine, input),
                        catalogue,
                        cancellationToken
                    )
                    : workflow.StartAsync(row, input, catalogue, cancellationToken),
            cancellationToken
        );
        await AppendProposalForReviewAsync(row, cancellationToken);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await authoring.GetTargetAsync(considerationSlug, cancellationToken, activityKey);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentTargetAsync(target.ConsiderationId, activityKey, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewPreparationDetail> ApplyProposalAsync(
        string considerationSlug,
        Guid conversationId,
        ApplyInterviewPreparationProposal request,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        try
        {
            await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            await authoring.GetTargetAsync(considerationSlug, cancellationToken, activityKey);
            await ConsiderationQueries.LockContextAsync(db, considerationSlug, cancellationToken);
            var target = await authoring.GetTargetAsync(
                considerationSlug,
                cancellationToken,
                activityKey
            );
            var version = target.Version;
            if (version != request.ExpectedVersion)
                throw new HiringConflictException();
            var row = await GetOwnedConversationForUpdateAsync(
                target.ConsiderationId,
                activityKey,
                conversationId,
                request.ConversationVersion,
                cancellationToken
            );
            if (row.InputVersion != version || row.Proposal is null)
                throw new HiringConflictException();
            await OpeningsQueries.LockAsync(db, target.Blueprint.OpeningSlug, cancellationToken);
            target = await authoring.GetTargetAsync(
                considerationSlug,
                cancellationToken,
                activityKey
            );
            if (row.InputSourceVersion != target.SourceVersion)
                throw new HiringConflictException();
            PreparationProposalRules.ValidateParticipants(row.ParticipantIds, target);
            PreparationProposalRules.Validate(
                row.Proposal,
                await CreateDraftInputAsync(
                    target,
                    "Apply reviewed preparation",
                    row.ParticipantIds,
                    cancellationToken
                ),
                CreateCatalogue(target, row.ParticipantIds).Items
            );
            await workflow.RunDecisionAsync(
                row,
                new(AuthoringReviewDecision.Accept),
                CreateCatalogue(target, row.ParticipantIds),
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
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.SerializationFailure
                            or PostgresErrorCodes.UniqueViolation
                    }
            )
        {
            throw new HiringConflictException();
        }
    }

    public async Task<InterviewPreparationConversation> DiscardProposalAsync(
        string considerationSlug,
        Guid conversationId,
        CloseInterviewPreparationConversation request,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(
            considerationSlug,
            cancellationToken,
            activityKey
        );
        var version = target.Version;
        var row = await GetOwnedConversationForUpdateAsync(
            target.ConsiderationId,
            activityKey,
            conversationId,
            request.ConversationVersion,
            cancellationToken
        );
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Discard),
            CreateCatalogue(target, row.ParticipantIds),
            cancellationToken
        );
        await AppendTranscriptEntryAsync(row, "activity", "discarded", cancellationToken);
        row.Status = "discarded";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(row, target, cancellationToken);
    }

    /// <summary>Loads this author's conversation for an exclusive update, checking its expected version and review state.</summary>
    /// <remarks>Requires an open transaction. NOWAIT reports a conflict rather than waiting behind another model turn.</remarks>
    private async Task<InterviewPreparationConversationRow> GetOwnedConversationForUpdateAsync(
        Guid considerationId,
        int activityKey,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        InterviewPreparationConversationRow row;
        try
        {
            row = await db
                .InterviewPreparationConversations.FromSqlInterpolated(
                    $"SELECT * FROM hiring.interview_preparation_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"ConsiderationId\" = {considerationId} AND \"ActivityKey\" = {activityKey} AND \"OwnerId\" = {owner} AND \"WorkflowVersion\" = {InterviewPreparationWorkflow.CheckpointVersion} FOR UPDATE NOWAIT"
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

    private static void ValidateInput(InterviewPreparationDraftInput input)
    {
        try
        {
            InterviewPreparationDraftAgent.CreateMessage(input);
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

    private async Task<InterviewPreparationDraftInput> CreateDraftInputAsync(
        InterviewPreparationTarget target,
        string instruction,
        IReadOnlyList<Guid> participantIds,
        CancellationToken cancellationToken
    ) =>
        new InterviewPreparationDraftInput(
            target.Case.Candidate.Name,
            target.Case.Context,
            target.Brief,
            target.IsBriefStale,
            target.Blueprint.Opening,
            target.Detail,
            participantIds.ToArray(),
            instruction
        )
        {
            Method = await methods.GetContextAsync(cancellationToken),
        };

    internal static PreparationCatalogueTools CreateCatalogue(
        InterviewPreparationTarget target,
        IReadOnlyList<Guid> participantIds
    )
    {
        var allowed = target
            .Pool.Members.Where(x =>
                x.IsActive && (participantIds.Count == 0 || participantIds.Contains(x.PersonId))
            )
            .Select(x => x.PersonId)
            .ToArray();
        var items = target
            .Materials.Where(x => x.IsActive && x.IsLatest)
            .Select(source => new PreparationCatalogueItem(
                source.Material,
                source.Content,
                target
                    .Blueprint.Content.Sections.Select(
                        section => new PreparationMaterialEligibility(
                            section.Key,
                            allowed
                                .Where(id =>
                                    InterviewPreparationRules.IsEligible(
                                        source,
                                        section,
                                        id,
                                        target.Pool
                                    )
                                )
                                .ToArray()
                        )
                    )
                    .Where(x => x.PersonIds.Count > 0)
                    .ToArray()
            ))
            .Where(x => x.EligibleFor.Count > 0)
            .ToArray();
        return new(items);
    }

    private InterviewPreparationTranscript CreateTranscript(
        InterviewPreparationConversationRow row
    ) => new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        InterviewPreparationConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        InterviewPreparationConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        InterviewPreparationConversationRow row,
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
            await GetCurrentTargetAsync(row.ConsiderationId, row.ActivityKey, cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            InterviewPreparationConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.ConsiderationId,
                    row.ActivityKey,
                    row.Id,
                    row.Version,
                    cancellationToken,
                    "preparing"
                );
                retained.Deployment = row.Deployment;
                retained.Status = "failed";
                retained.UpdatedAt = clock.GetUtcNow();
                await DiscardEarlierFailedAsync(retained, cancellationToken);
            }
            else
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.ConsiderationId,
                    row.ActivityKey,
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

    /// <summary>Discards this owner's earlier failed initial conversations so at most one stays failed.</summary>
    /// <remarks>
    /// Requires the open failure-retention transaction. The customer runtime can update conversation rows
    /// but cannot delete them or their append-only transcript, so a replaced failure is closed as
    /// discarded rather than removed. The status change is one conditional statement that leaves the row
    /// version and transcript alone, so two concurrent denied attempts that discard the same earlier row
    /// cannot fail each other with a concurrency conflict. UpdatedAt is kept so the new failure remains
    /// the latest conversation.
    /// </remarks>
    private async Task DiscardEarlierFailedAsync(
        InterviewPreparationConversationRow failed,
        CancellationToken cancellationToken
    )
    {
        await db
            .InterviewPreparationConversations.Where(x =>
                x.ConsiderationId == failed.ConsiderationId
                && x.ActivityKey == failed.ActivityKey
                && x.OwnerId == failed.OwnerId
                && x.WorkflowVersion == failed.WorkflowVersion
                && x.Id != failed.Id
                && x.Status == "failed"
            )
            .ExecuteUpdateAsync(
                x => x.SetProperty(row => row.Status, "discarded"),
                cancellationToken
            );
    }

    private async Task<InterviewPreparationTarget> GetCurrentTargetAsync(
        Guid id,
        int activityKey,
        CancellationToken cancellationToken
    )
    {
        var slug = await db
            .Considerations.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => x.Slug)
            .SingleAsync(cancellationToken);
        return await authoring.GetTargetAsync(slug, cancellationToken, activityKey);
    }

    private async Task<InterviewPreparationConversation> GetConversationDetailAsync(
        InterviewPreparationConversationRow row,
        InterviewPreparationTarget target,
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
            target.Version != row.InputVersion || row.InputSourceVersion != target.SourceVersion
        )
        {
            ParticipantIds = row.ParticipantIds.ToArray(),
            Materials = target
                .Materials.Where(x =>
                    row.Proposal?.Sections.Any(s =>
                        s.Materials.Any(m =>
                            m.Slug == x.Material.Slug && m.Revision == x.Material.Revision
                        )
                    ) == true
                )
                .Select(x => x.Material)
                .ToArray(),
            Analysis = row.Proposal is null
                ? []
                : InterviewPreparationRules.Analyze(
                    row.Proposal.Sections.Select(selection => new PreparedInterviewSection(
                            target.Blueprint.Content.Sections.SingleOrDefault(x =>
                                x.Key == selection.SectionKey
                            ) ?? new(selection.SectionKey, selection.SectionKey, "", "", null, []),
                            selection
                        ))
                        .ToArray(),
                    target.Pool,
                    target.Materials
                ),
        };
    }
}
