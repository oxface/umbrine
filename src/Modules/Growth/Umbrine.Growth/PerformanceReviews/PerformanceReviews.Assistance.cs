using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews.Assistance;
using Umbrine.Inference.Allowance;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews : IPerformanceReviewAssistance
{
    public async Task<GrowthAssistanceStatus> StatusAsync(
        Guid reviewId,
        CancellationToken cancellationToken
    )
    {
        await GetAsync(reviewId, cancellationToken);
        return new(
            inferenceClients.IsAvailable
                && await allowance.IsConfiguredAsync(db.RequiredOrganization, cancellationToken)
        );
    }

    private async Task<ReviewDraftInput> CaptureDraftInputAsync(
        Guid reviewId,
        ReviewAssistanceKind kind,
        Guid? participantId,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        var row = await RequiredAsync(reviewId, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!Enum.IsDefined(kind))
            throw new GrowthValidationException("growth.review.assistance-kind-invalid");
        if (kind == ReviewAssistanceKind.Preparation)
        {
            if (!access.Prepare)
                throw new AccessDeniedException();
            if (participantId != null)
                throw new GrowthConflictException();
        }
        else if (
            kind is ReviewAssistanceKind.Consolidation or ReviewAssistanceKind.ConsolidationCoverage
        )
        {
            if (!access.Consolidate)
                throw new AccessDeniedException();
            if (participantId != null)
                throw new GrowthConflictException();
        }
        else
        {
            if (kind == ReviewAssistanceKind.SelfCoverage && !access.Employee)
                throw new AccessDeniedException();
            if (
                !access.Contribute
                || !row.Participants.Any(x =>
                    x.Id == participantId && x.IsActive && x.UserId == access.UserId
                )
            )
                throw new AccessDeniedException();
        }

        var candidates =
            kind == ReviewAssistanceKind.Preparation
                ? await CandidatesAsync(cancellationToken)
                : [];
        var catalogue = new List<SkillSummary>();
        if (kind == ReviewAssistanceKind.Preparation)
        {
            for (var index = 0; ; index++)
            {
                var page = await SkillsAsync(new(index, 100), null, cancellationToken);
                catalogue.AddRange(page.Items);
                if (page.Items.Count == 0 || catalogue.Count >= page.TotalCount)
                    break;
            }
        }

        var detail = await DetailAsync(row, access, cancellationToken);
        return new(
            kind,
            participantId,
            instruction,
            detail,
            candidates,
            catalogue,
            ReviewCoverageSources.IsCoverage(kind)
                ? ReviewCoverageSources.Capture(kind, participantId, detail)
                : null
        );
    }

    private async Task<ReviewDraftInput> CaptureEditableDraftInputAsync(
        Guid reviewId,
        ReviewAssistanceKind kind,
        Guid? participantId,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        var input = await CaptureDraftInputAsync(
            reviewId,
            kind,
            participantId,
            instruction,
            cancellationToken
        );
        if (
            kind == ReviewAssistanceKind.Preparation && !input.Review.CanPrepare
            || kind
                is ReviewAssistanceKind.Consolidation
                    or ReviewAssistanceKind.ConsolidationCoverage
                && !input.Review.CanConsolidate
        )
            throw new GrowthConflictException();
        if (kind is ReviewAssistanceKind.Contribution or ReviewAssistanceKind.SelfCoverage)
        {
            var participant = input.Review.Participants.Single(x => x.Id == participantId);
            if (
                !input.Review.CanContribute
                || participant.Submitted && !participant.NeedsRevision
                || input.Review.Stages.Single(x => x.Key == participant.StageKey).Position
                    != input.Review.Stages.First(x => !x.IsClosed).Position
            )
                throw new GrowthConflictException();
        }

        return input;
    }

    public async Task<ReviewAssistantConversation?> LatestAsync(
        Guid reviewId,
        ReviewAssistanceKind kind,
        Guid? participantId,
        CancellationToken cancellationToken
    )
    {
        var input = await CaptureDraftInputAsync(
            reviewId,
            kind,
            participantId,
            "",
            cancellationToken
        );
        var (user, _) = await ActorAsync(cancellationToken);
        var row = await DraftsFor(reviewId, user, kind, participantId)
            .AsNoTracking()
            .Where(x => x.Status != "discarded" || x.Proposal != null)
            .OrderBy(x => x.Status == "failed")
            .ThenByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row == null ? null : await DraftDetailAsync(row, input, cancellationToken);
    }

    public async Task<ReviewAssistantConversation> GenerateAsync(
        Guid reviewId,
        GenerateReviewDraft request,
        CancellationToken cancellationToken
    )
    {
        var input = await CaptureEditableDraftInputAsync(
            reviewId,
            request.Kind,
            request.ParticipantId,
            request.Instruction,
            cancellationToken
        );
        if (input.Review.Version != request.ExpectedReviewVersion)
            throw new GrowthConflictException();
        if (string.IsNullOrWhiteSpace(request.Instruction))
            throw new GrowthValidationException("growth.review.assistance-instruction-required");
        GrowthDraftRuntime.ValidateInput(input, ReviewDraftAgent.Message);
        var (user, _) = await ActorAsync(cancellationToken);
        var row = new ReviewDraftConversationRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            ReviewId = reviewId,
            OwnerId = user,
            Kind = request.Kind,
            ParticipantId = request.ParticipantId,
            SourceKey = input.SourceKey(),
            CoverageSource = input.Coverage is null
                ? null
                : JsonSerializer.SerializeToDocument(input.Coverage),
            UpdatedAt = clock.GetUtcNow(),
        };
        // Commit the FK insertion before inference so it cannot hold a parent KEY SHARE lock through a provider turn.
        await using (var preparation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            db.ReviewDraftConversations.Add(row);
            await db.SaveChangesAsync(cancellationToken);
            await new ReviewDraftTranscript(db, row).AppendAsync(
                "instruction",
                request.Instruction,
                null,
                clock.GetUtcNow(),
                cancellationToken
            );
            await preparation.CommitAsync(cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        row = await LockDraftAsync(reviewId, row.Id, row.Version, "preparing", cancellationToken);
        try
        {
            await draftRunner.RunAsync(row, input, null, cancellationToken);
        }
        catch (Exception error)
            when (error
                    is PerformanceReviewAssistanceUnavailableException
                        or InferenceAllowanceException
            )
        {
            // Roll back provisional checkpoints, then record the failed turn so the unfinished
            // preparation never stays the latest conversation.
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();

            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            await LockFailureTargetAsync(row, cancellationToken);
            row = await LockDraftAsync(
                reviewId,
                row.Id,
                row.Version,
                "preparing",
                cancellationToken
            );
            await CaptureDraftInputAsync(
                reviewId,
                row.Kind,
                row.ParticipantId,
                "",
                cancellationToken
            );

            await DiscardEarlierFailedDraftsAsync(row, cancellationToken);
            row.Status = "failed";
            row.UpdatedAt = clock.GetUtcNow();
            row.Version++;
            await new ReviewDraftTranscript(db, row).AppendAsync(
                "activity",
                "failed",
                null,
                row.UpdatedAt,
                cancellationToken
            );
            await db.SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }

        var current = await CaptureDraftInputAsync(
            reviewId,
            row.Kind,
            row.ParticipantId,
            "",
            cancellationToken
        );
        row.Status = "review";
        row.UpdatedAt = clock.GetUtcNow();
        row.Version++;
        await new ReviewDraftTranscript(db, row).AppendAsync(
            "proposal",
            "proposal",
            row.Proposal!.Deserialize<ReviewDraftProposal>(),
            clock.GetUtcNow(),
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DraftDetailAsync(row, current, cancellationToken);
    }

    public async Task<ReviewAssistantConversation> RefineAsync(
        Guid reviewId,
        Guid conversationId,
        RefineReviewDraft request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockDraftAsync(
            reviewId,
            conversationId,
            request.ExpectedVersion,
            "review",
            cancellationToken
        );
        var input = await CaptureEditableDraftInputAsync(
            reviewId,
            row.Kind,
            row.ParticipantId,
            request.Instruction,
            cancellationToken
        );
        var transcript = new ReviewDraftTranscript(db, row);
        if (
            (await transcript.ReadAsync(cancellationToken)).Count(x => x.Role == "user")
            >= AgentHistoryPolicy.MaximumConversationTurns
        )
            throw new GrowthValidationException("growth.assistance.turn-limit");
        if (string.IsNullOrWhiteSpace(request.Instruction))
            throw new GrowthValidationException("growth.review.assistance-instruction-required");
        GrowthDraftRuntime.ValidateInput(input, ReviewDraftAgent.Message);
        await transcript.AppendAsync(
            "instruction",
            request.Instruction,
            null,
            clock.GetUtcNow(),
            cancellationToken
        );

        // Earlier turns and the previous proposal can hold sources outside the current selection.
        var resumes = GrowthRefinementContext.ResumesWorkingHistory(
            row.SourceKey,
            input.SourceKey()
        );
        try
        {
            await draftRunner.RunAsync(
                row,
                input,
                resumes ? ReviewDraftDecision.Refine : null,
                cancellationToken
            );
        }
        catch (Exception error)
            when (error
                    is PerformanceReviewAssistanceUnavailableException
                        or InferenceAllowanceException
            )
        {
            // Roll back provisional checkpoints and the instruction, then record the failed turn
            // without advancing the selected proposal.
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await CaptureDraftInputAsync(
                reviewId,
                row.Kind,
                row.ParticipantId,
                "",
                cancellationToken
            );
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            row = await LockDraftAsync(
                reviewId,
                conversationId,
                request.ExpectedVersion,
                "review",
                cancellationToken
            );
            row.UpdatedAt = clock.GetUtcNow();
            row.Version++;
            transcript = new ReviewDraftTranscript(db, row);
            await transcript.AppendAsync(
                "instruction",
                request.Instruction,
                null,
                row.UpdatedAt,
                cancellationToken
            );
            await transcript.AppendAsync(
                "activity",
                "failed",
                null,
                row.UpdatedAt,
                cancellationToken
            );
            await db.SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }

        row.SourceKey = input.SourceKey();
        row.CoverageSource = input.Coverage is null
            ? null
            : JsonSerializer.SerializeToDocument(input.Coverage);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await transcript.AppendAsync(
            "proposal",
            "proposal",
            row.Proposal!.Deserialize<ReviewDraftProposal>(),
            row.UpdatedAt,
            cancellationToken
        );
        var current = await CaptureDraftInputAsync(
            reviewId,
            row.Kind,
            row.ParticipantId,
            "",
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DraftDetailAsync(row, current, cancellationToken);
    }

    public async Task<PerformanceReviewDetail> AdoptAsync(
        Guid reviewId,
        Guid conversationId,
        AdoptReviewDraft request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockDraftAsync(
            reviewId,
            conversationId,
            request.ExpectedVersion,
            "review",
            cancellationToken
        );
        await LockAsync(reviewId, cancellationToken);
        var input = await CaptureEditableDraftInputAsync(
            reviewId,
            row.Kind,
            row.ParticipantId,
            "",
            cancellationToken
        );
        if (
            input.Review.Version != request.ExpectedReviewVersion
            || input.SourceKey() != row.SourceKey
            || row.Proposal == null
        )
            throw new GrowthConflictException();
        var proposal = row.Proposal.Deserialize<ReviewDraftProposal>()!;
        ReviewDraftAgent.Validate(proposal, input);
        await draftRunner.RunAsync(row, null, ReviewDraftDecision.Adopt, cancellationToken);
        PerformanceReviewDetail result;
        if (ReviewCoverageSources.IsCoverage(row.Kind))
            result = await AttachCoverageAsync(row, input, proposal.Coverage!, cancellationToken);
        else if (row.Kind == ReviewAssistanceKind.Preparation)
            result = await SavePreparationCoreAsync(
                reviewId,
                new(proposal.Preparation!, input.Review.Version),
                cancellationToken
            );
        else if (row.Kind == ReviewAssistanceKind.Contribution)
            result = await SaveContributionCoreAsync(
                reviewId,
                row.ParticipantId!.Value,
                new(
                    input.Review.Participants.Single(x => x.Id == row.ParticipantId).Version,
                    proposal.Contribution!
                ),
                cancellationToken
            );
        else
            result = await SaveConsolidationCoreAsync(
                reviewId,
                new(
                    input.Review.Version,
                    input.Review.Consolidation!.Version,
                    proposal.Contribution! with
                    {
                        Skills = proposal
                            .Contribution.Skills.Select(finding =>
                                finding with
                                {
                                    ExperienceConfirmation = input
                                        .Review.Consolidation.Content.Skills.SingleOrDefault(x =>
                                            x.SkillSlug == finding.SkillSlug
                                        )
                                        ?.ExperienceConfirmation,
                                }
                            )
                            .ToArray(),
                    }
                ),
                cancellationToken
            );
        row.Status = "applied";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await new ReviewDraftTranscript(db, row).AppendAsync(
            "activity",
            "applied",
            null,
            row.UpdatedAt,
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task DiscardAsync(
        Guid reviewId,
        Guid conversationId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockDraftAsync(
            reviewId,
            conversationId,
            expectedVersion,
            "review",
            cancellationToken
        );
        await CaptureDraftInputAsync(reviewId, row.Kind, row.ParticipantId, "", cancellationToken);
        await draftRunner.RunAsync(row, null, ReviewDraftDecision.Discard, cancellationToken);
        row.Status = "discarded";
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await new ReviewDraftTranscript(db, row).AppendAsync(
            "activity",
            "discarded",
            null,
            row.UpdatedAt,
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private IQueryable<ReviewDraftConversationRow> DraftsFor(
        Guid reviewId,
        Guid owner,
        ReviewAssistanceKind kind,
        Guid? participantId
    ) =>
        db.ReviewDraftConversations.Where(x =>
            x.ReviewId == reviewId
            && x.OwnerId == owner
            && x.Kind == kind
            && x.ParticipantId == participantId
        );

    /// <summary>Serializes failure retention for one author and target in the caller's transaction.</summary>
    /// <remarks>Recheck live source access after this wait and before writing any failure state.</remarks>
    private Task<int> LockFailureTargetAsync(
        ReviewDraftConversationRow row,
        CancellationToken cancellationToken
    )
    {
        var key =
            $"growth:review-draft-failure:{row.OrganizationId:D}:{row.OwnerId:D}:{row.ReviewId:D}:{row.Kind}:{row.ParticipantId:D}";
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }

    private Task<int> DiscardEarlierFailedDraftsAsync(
        ReviewDraftConversationRow row,
        CancellationToken cancellationToken
    ) =>
        DraftsFor(row.ReviewId, row.OwnerId, row.Kind, row.ParticipantId)
            .Where(x => x.Id != row.Id && x.Status == "failed")
            .ExecuteUpdateAsync(
                x => x.SetProperty(draft => draft.Status, "discarded"),
                cancellationToken
            );

    private async Task<ReviewDraftConversationRow> LockDraftAsync(
        Guid reviewId,
        Guid id,
        long version,
        string status,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await ActorAsync(cancellationToken);
        foreach (
            var entry in db
                .ChangeTracker.Entries<ReviewDraftConversationRow>()
                .Where(x => x.Entity.Id == id)
                .ToArray()
        )
            entry.State = EntityState.Detached;
        ReviewDraftConversationRow row;
        try
        {
            row = await db
                .ReviewDraftConversations.FromSqlInterpolated(
                    $"SELECT * FROM growth.review_draft_conversations WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} AND \"ReviewId\" = {reviewId} AND \"OwnerId\" = {user} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new GrowthNotFoundException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new GrowthConflictException();
        }

        if (row.Version != version || row.Status != status)
            throw new GrowthConflictException();
        return row;
    }

    private async Task<ReviewAssistantConversation> DraftDetailAsync(
        ReviewDraftConversationRow row,
        ReviewDraftInput input,
        CancellationToken cancellationToken
    ) =>
        new(
            row.Id,
            row.Version,
            row.Kind,
            row.ParticipantId,
            row.Status,
            row.SourceKey != input.SourceKey(),
            row.Proposal?.Deserialize<ReviewDraftProposal>(),
            await new ReviewDraftTranscript(db, row).ReadAsync(cancellationToken),
            row.CoverageSource?.Deserialize<ReviewCoverageContext>()
        );
}
