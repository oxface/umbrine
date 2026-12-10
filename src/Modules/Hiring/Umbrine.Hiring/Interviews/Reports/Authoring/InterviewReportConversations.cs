using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.Interviews.Reports.Authoring;

internal sealed class InterviewReportConversations(
    HiringDbContext db,
    IInterviewReportAuthoring authoring,
    InterviewSessionAccess authorization,
    InterviewReportFormatDefaultsService formatDefaults,
    IInferenceChatClients clients,
    IInferenceAllowance allowance,
    TimeProvider clock,
    InterviewReportWorkflowRunner workflow
) : IInterviewReportConversations
{
    public async Task<InterviewReportAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureActiveMemberAsync(cancellationToken);
        return new(
            clients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    public async Task<InterviewReportConversation?> GetLatestConversationAsync(
        string interviewSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureActiveMemberAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
        var version = target.Version;
        var owner = authorization.CurrentUserId;
        var row = await db
            .InterviewReportConversations.AsNoTracking()
            .Where(x =>
                x.SessionId == target.SessionId
                && x.OwnerId == owner
                && x.WorkflowVersion == InterviewReportWorkflow.CheckpointVersion
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null
            ? null
            : await GetConversationDetailAsync(row, version, cancellationToken);
    }

    public async Task<InterviewReportConversation> GenerateProposalAsync(
        string interviewSlug,
        GenerateInterviewReportProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureActiveMemberAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Instruction))
            request = request with
            {
                Instruction =
                    "Draft my private assessment from the selected notes and optional transcript against the retained interview rubrics. Leave unsupported areas unassessed.",
            };
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        target.EnsureDraft();
        var input = await CreateTurnInputAsync(target, request.Instruction, cancellationToken);
        // Validate packed input before reserving quota or recording a conversation.
        ValidateInput(input);
        var row = new InterviewReportConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            SessionId = target.SessionId,
            OwnerId = authorization.CurrentUserId,
            Status = "preparing",
            InputVersion = version,
            InputSourceVersion = target.SourceVersion,
            WorkflowVersion = InterviewReportWorkflow.CheckpointVersion,
            Model = InterviewReportDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        // Release the parent FK's KEY SHARE lock before waiting on the provider.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.InterviewReportConversations.Add(row);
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
            target.SessionId,
            row.Id,
            row.Version,
            cancellationToken,
            "preparing"
        );
        await RunProposalAsync(
            row,
            request.Instruction,
            async () =>
            {
                (await authoring.GetTargetAsync(interviewSlug, cancellationToken)).EnsureDraft();
                await AppendTranscriptEntryAsync(row, "activity", "drafting", cancellationToken);
                await workflow.StartAsync(row, input, cancellationToken);
                row.Status = "review";
                await AppendProposalForReviewAsync(row, cancellationToken);
                (await authoring.GetTargetAsync(interviewSlug, cancellationToken)).EnsureDraft();
                await db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(target.SessionId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewReportConversation> RefineProposalAsync(
        string interviewSlug,
        Guid conversationId,
        RefineInterviewReportProposal request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureActiveMemberAsync(cancellationToken);
        ValidateInstruction(request.Instruction);
        if (!Enum.IsDefined(request.Scope))
            throw new HiringValidationException("hiring.report.invalid");

        var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
        var version = target.Version;
        if (version != request.ExpectedVersion)
            throw new HiringConflictException();
        target.EnsureDraft();
        var input = await CreateTurnInputAsync(target, request.Instruction, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedConversationForUpdateAsync(
            target.SessionId,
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
        var layoutOnly = request.Scope != InterviewReportRefinementScope.General;
        // Layout-only refinement edits the retained proposal, so it requires one from current sources.
        if (
            layoutOnly
            && (
                retained.PreviousProposal is null
                || row.InputVersion != version
                || target.Detail.IsSourceChanged
            )
        )
            throw new HiringConflictException();

        input = input with
        {
            PreviousProposal = retained.PreviousProposal,
            LayoutScope = layoutOnly ? request.Scope : null,
        };
        if (layoutOnly)
            _ = InterviewReportRules.CreateLayoutBaseline(input);

        ValidateInput(input);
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
            async () =>
            {
                if (retained.ResumesWorkingHistory)
                    await workflow.RunDecisionAsync(
                        row,
                        new(AuthoringReviewDecision.Refine, input),
                        cancellationToken
                    );
                else
                    await workflow.StartAsync(row, input, cancellationToken);

                await AppendProposalForReviewAsync(row, cancellationToken);
                row.Version++;
                row.UpdatedAt = clock.GetUtcNow();
                (await authoring.GetTargetAsync(interviewSlug, cancellationToken)).EnsureDraft();
                await db.SaveChangesAsync(cancellationToken);
            },
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return await GetConversationDetailAsync(
            row,
            await GetCurrentVersionAsync(target.SessionId, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewReportDetail> ApplyProposalAsync(
        string interviewSlug,
        Guid conversationId,
        ApplyInterviewReportProposal request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await authorization.EnsureActiveMemberAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken
            );
            var beforeLock = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            await InterviewReportQueries.LockSourcesAsync(
                db,
                beforeLock.SessionId,
                authorization.CurrentUserId,
                cancellationToken
            );
            var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            var version = target.Version;
            if (version != request.ExpectedVersion)
                throw new HiringConflictException();
            var row = await GetOwnedConversationForUpdateAsync(
                target.SessionId,
                conversationId,
                request.ConversationVersion,
                cancellationToken
            );
            if (row.InputVersion != version || row.Proposal is null)
                throw new HiringConflictException();
            target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            if (row.InputSourceVersion != target.SourceVersion)
                throw new HiringConflictException();
            target.EnsureDraft();
            InterviewReportRules.ValidateProposal(
                row.Proposal,
                CreateDraftInput(target, "Apply reviewed assessment")
            );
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
        catch (Exception error) when (InterviewReportQueries.IsWriteConflict(error))
        {
            throw new HiringConflictException();
        }
    }

    public async Task<InterviewReportConversation> DiscardProposalAsync(
        string interviewSlug,
        Guid conversationId,
        CloseInterviewReportConversation request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureActiveMemberAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
        var version = target.Version;
        var row = await GetOwnedConversationForUpdateAsync(
            target.SessionId,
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
    private async Task<InterviewReportConversationRow> GetOwnedConversationForUpdateAsync(
        Guid sessionId,
        Guid conversationId,
        long expectedConversationVersion,
        CancellationToken cancellationToken,
        string expectedStatus = "review"
    )
    {
        var owner = authorization.CurrentUserId;
        // NOWAIT returns a conflict for another request instead of blocking a second model call.
        InterviewReportConversationRow row;
        try
        {
            row = await db
                .InterviewReportConversations.FromSqlInterpolated(
                    $"SELECT * FROM hiring.interview_report_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {conversationId} AND \"SessionId\" = {sessionId} AND \"OwnerId\" = {owner} AND \"WorkflowVersion\" = {InterviewReportWorkflow.CheckpointVersion} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new InterviewSessionNotFoundException();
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

    private static void ValidateInput(InterviewReportDraftInput input)
    {
        try
        {
            InterviewReportDraftAgent.CreateMessage(input);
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

    private async Task<InterviewReportDraftInput> CreateTurnInputAsync(
        InterviewReportTarget target,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        // Presentation defaults belong to this model turn, not the report or its source fingerprint.
        var formats = await formatDefaults.ReadForAuthorizedUseAsync(cancellationToken);
        return CreateDraftInput(target, instruction) with
        {
            OverallSummaryFormat = formats.OverallSummary,
            CriterionFindingFormat = formats.CriterionFinding,
        };
    }

    private static InterviewReportDraftInput CreateDraftInput(
        InterviewReportTarget target,
        string instruction
    ) =>
        new(
            target.Detail.Interview.CandidateName,
            target.Detail.Interview.OpeningName,
            // An unresolved Opening target has no level in the retained rubric, so it is never compared.
            target
                .Detail.Interview.Criteria.Select(x => x with { UnresolvedTargetLevelKey = null })
                .ToArray(),
            InterviewReportRules.SelectSources(target.Detail.Sources, target.Detail.Notes),
            target.Content,
            instruction
        )
        {
            OverallRating = target.Detail.OverallRating,
            ImpressionComment = target.Detail.ImpressionComment,
            Methods = target.Detail.Methods,
            OpeningDescription = target.Detail.Interview.OpeningDescription,
        };

    private InterviewReportTranscript CreateTranscript(InterviewReportConversationRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendTranscriptEntryAsync(
        InterviewReportConversationRow row,
        string type,
        string text,
        CancellationToken cancellationToken
    ) => CreateTranscript(row).AppendAsync(type, text, null, clock.GetUtcNow(), cancellationToken);

    private async Task AppendProposalForReviewAsync(
        InterviewReportConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var proposal = row.Proposal ?? throw new HiringConflictException();
        await CreateTranscript(row)
            .AppendAsync("proposal", "proposal", proposal, clock.GetUtcNow(), cancellationToken);
        await AppendTranscriptEntryAsync(row, "activity", "review", cancellationToken);
    }

    private async Task RunProposalAsync(
        InterviewReportConversationRow row,
        string instruction,
        Func<Task> run,
        CancellationToken cancellationToken
    )
    {
        var previousCheckpointId = row.CheckpointId;
        var previousVersion = row.Version;
        try
        {
            await run();
        }
        catch (Exception error)
            when (error
                    is AuthoringUnavailableException
                        or InferenceAllowanceException
                        or HiringValidationException { Code: "hiring.report.completed" }
            )
        {
            // Provider failure or report completion cannot commit a new context/checkpoint/proposal.
            // Retain the failed turn after rollback, preserving its original error and selected head.
            var transaction = db.Database.CurrentTransaction!;
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await GetCurrentTargetAsync(row.SessionId, cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            InterviewReportConversationRow retained;
            if (previousCheckpointId is null)
            {
                retained = await GetOwnedConversationForUpdateAsync(
                    row.SessionId,
                    row.Id,
                    previousVersion,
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
                    row.SessionId,
                    row.Id,
                    previousVersion,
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
        InterviewReportConversationRow failed,
        CancellationToken cancellationToken
    )
    {
        await db
            .InterviewReportConversations.Where(x =>
                x.SessionId == failed.SessionId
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

    private async Task<InterviewReportTarget> GetCurrentTargetAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var slug = await db
            .InterviewSessions.AsNoTracking()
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

    private async Task<InterviewReportConversation> GetConversationDetailAsync(
        InterviewReportConversationRow row,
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
                    != await GetCurrentSourceVersionAsync(row.SessionId, cancellationToken)
        );
    }
}
