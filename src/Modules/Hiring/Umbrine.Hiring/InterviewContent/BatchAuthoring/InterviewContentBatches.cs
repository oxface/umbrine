using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;

namespace Umbrine.Hiring.InterviewContent.BatchAuthoring;

internal sealed class InterviewContentBatches(
    HiringDbContext db,
    InterviewContentAuthorization authorization,
    ICriteriaService criteria,
    InterviewContentSources sources,
    InterviewContentLibraryContext library,
    InterviewContentLibraryLocks libraryLocks,
    IInterviewMethods methods,
    IInterviewContentAuthoring authoring,
    InterviewContentBatchWorkflowRunner workflow,
    IInferenceChatClients clients,
    TimeProvider clock
) : IInterviewContentBatches
{
    public async Task<InterviewContentBatch?> GetLatestAsync(
        string criterionSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await criteria.GetAsync(criterionSlug, cancellationToken);
        var row = await db
            .InterviewContentBatches.AsNoTracking()
            .Where(x =>
                x.OwnerId == authorization.CurrentUserId && x.CriterionSlug == criterionSlug
            )
            .OrderByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : await GetDetailAsync(row, cancellationToken);
    }

    public async Task<InterviewContentBatch> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        var row = await db
            .InterviewContentBatches.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == id && x.OwnerId == authorization.CurrentUserId,
                cancellationToken
            )
            ?? throw new InterviewContentNotFoundException();
        return await GetDetailAsync(row, cancellationToken);
    }

    public async Task<InterviewContentBatch> GenerateAsync(
        GenerateInterviewContentBatch request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Instruction))
            request = request with
            {
                Instruction =
                    "Draft the requested number and kind of interview items from the selected criterion rubric, Background notes and technology context. Use the library context to avoid equivalent questions and respect personal exclusions.",
            };
        if (!clients.IsAvailable)
            throw new AuthoringUnavailableException("inference.unavailable");
        if (
            request.Notes is null
            || request.Notes.Length > 128000
            || request.Count is < 1 or > 10
            || !Enum.IsDefined(request.Kind)
        )
            throw new HiringValidationException("hiring.content.invalid");
        if (request.TechnologyContext?.Length > 8000)
            throw new HiringValidationException("hiring.content.invalid");
        var row = new InterviewContentBatchRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            OwnerId = authorization.CurrentUserId,
            CriterionSlug = request.CriterionSlug,
            Revision = request.Revision,
            Kind = request.Kind,
            Count = request.Count,
            Notes = request.Notes,
            TechnologyContext = request.TechnologyContext,
            WorkflowVersion = InterviewContentBatchWorkflow.CheckpointVersion,
            Model = InterviewContentDraftAgent.DefaultModel,
            UpdatedAt = clock.GetUtcNow(),
        };
        var input = await CreateInputAsync(row, request.Instruction, cancellationToken);
        row.InputSourceVersion = InterviewContentLibraryContext.Version(
            input.Criteria,
            input.Library
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.InterviewContentBatches.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        await PrepareTurnAsync(row, request.Instruction, cancellationToken);
        await RunProposalAsync(
            row,
            request.Instruction,
            () => workflow.StartAsync(row, input, cancellationToken),
            cancellationToken
        );
        await FinishTurnAsync(row, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(row, cancellationToken);
    }

    public async Task<InterviewContentBatch> RefineAsync(
        Guid id,
        RefineInterviewContentBatch request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedForUpdateAsync(id, request.ExpectedVersion, cancellationToken);
        var input = await CreateInputAsync(row, request.Instruction, cancellationToken);
        if (
            (await Transcript(row).ReadAllAsync(cancellationToken)).Count(x => x.Role == "user")
            >= AuthoringHistoryPolicy.MaximumConversationTurns
        )
            throw new HiringValidationException("hiring.assistance.conversation-full");

        // Earlier turns and the latest proposal may carry removed library or rubric text.
        var sourceVersion = InterviewContentLibraryContext.Version(input.Criteria, input.Library);
        var retained = AuthoringRefinementContext.Select(
            row.InputSourceVersion,
            sourceVersion,
            row.Proposal
        );
        input = input with { CurrentDraft = retained.PreviousProposal };
        row.InputSourceVersion = sourceVersion;
        await PrepareTurnAsync(row, request.Instruction, cancellationToken);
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
        await FinishTurnAsync(row, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(row, cancellationToken);
    }

    public async Task<InterviewContentBatch> ApplyAsync(
        Guid id,
        ApplyInterviewContentBatch request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedForUpdateAsync(id, request.ExpectedVersion, cancellationToken);
        var proposal = row.Proposal ?? throw new HiringConflictException();
        if (
            request.SelectedIndices is null
            || request.SelectedIndices.Count == 0
            || request.SelectedIndices.Distinct().Count() != request.SelectedIndices.Count
            || request.SelectedIndices.Any(index => index < 0 || index >= proposal.Items.Count)
        )
            throw new HiringValidationException("hiring.content.invalid");
        await sources.LockAsync(SourceDraft(row), cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var input = await CreateInputAsync(row, "Apply reviewed proposals.", cancellationToken);
        if (
            row.InputSourceVersion
            != InterviewContentLibraryContext.Version(input.Criteria, input.Library)
        )
            throw new HiringConflictException();
        InterviewContentBatchRules.ValidateProposal(
            proposal,
            input.Count,
            input.Criteria,
            input.Library
        );
        await workflow.RunDecisionAsync(
            row,
            new(AuthoringReviewDecision.Accept),
            cancellationToken
        );
        for (var index = 0; index < proposal.Items.Count; index++)
        {
            if (request.SelectedIndices.Contains(index))
            {
                var created = await authoring.CreateDraftFromProposalAsync(
                    row.Kind,
                    proposal.Items[index],
                    row.Notes,
                    row.Id,
                    cancellationToken
                );
                row.CreatedSlugs.Add(created.Slug);
            }
            else
                RememberExclusion(proposal.Items[index], "");
        }

        row.Status = "applied";
        await AppendActivityAsync(row, "applied", cancellationToken);
        await SaveCompletionAsync(row, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(row, cancellationToken);
    }

    public async Task<InterviewContentBatch> DiscardAsync(
        Guid id,
        CloseInterviewContentBatch request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetOwnedForUpdateAsync(id, request.ExpectedVersion, cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        foreach (var item in row.Proposal?.Items ?? [])
            RememberExclusion(item, request.Reason);
        // Discard closes the application review; it does not advance its retained checkpoint.
        // Source changes, workflow deployments or provider availability must not prevent cancellation.
        row.Status = "discarded";
        await AppendActivityAsync(row, "discarded", cancellationToken);
        await SaveCompletionAsync(row, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(row, cancellationToken);
    }

    private static InterviewContentDraft SourceDraft(InterviewContentBatchRow row) =>
        new(row.Kind, new("", "", "", "", "", ""), [new(row.CriterionSlug, row.Revision, [])]);

    private async Task<InterviewContentBatchInput> CreateInputAsync(
        InterviewContentBatchRow row,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(instruction))
            throw new HiringValidationException("hiring.assistance.instruction-invalid");
        var selected = await sources.ResolveAsync(SourceDraft(row), cancellationToken);
        var context = await library.ReadAsync(selected, null, cancellationToken);
        var input = new InterviewContentBatchInput(
            row.Notes,
            row.Kind,
            row.Count,
            selected,
            instruction,
            context,
            row.Proposal
        )
        {
            TechnologyContext = row.TechnologyContext,
            Method = await methods.GetContextAsync(cancellationToken),
        };
        try
        {
            InterviewContentDraftAgent.CreateBatchMessage(input);
        }
        catch (ArgumentException)
        {
            throw new HiringValidationException("hiring.assistance.input-too-long");
        }

        return input;
    }

    /// <summary>Locks only this author's review row; callers own the transaction. NOWAIT prevents a second inference turn from queueing.</summary>
    private async Task<InterviewContentBatchRow> GetOwnedForUpdateAsync(
        Guid id,
        long version,
        CancellationToken cancellationToken
    )
    {
        var organization = db.RequiredOrganization;
        var owner = authorization.CurrentUserId;
        try
        {
            var row = await db
                .InterviewContentBatches.FromSqlInterpolated(
                    $"SELECT * FROM hiring.interview_content_batches WHERE \"OrganizationId\" = {organization} AND \"Id\" = {id} AND \"OwnerId\" = {owner} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new InterviewContentNotFoundException();
            if (row.Version != version || row.Status != "review")
                throw new HiringConflictException();
            return row;
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.LockNotAvailable)
        {
            throw new HiringConflictException();
        }
    }

    private void RememberExclusion(InterviewContentProposal proposal, string reason) =>
        db.InterviewContentExclusions.Add(
            InterviewContentExclusionRow.Create(
                db.RequiredOrganization,
                authorization.CurrentUserId,
                null,
                proposal,
                reason,
                clock.GetUtcNow()
            )
        );

    private InterviewContentBatchTranscript Transcript(InterviewContentBatchRow row) =>
        new(db, db.RequiredOrganizationKey, row.Id.ToString("D"));

    private Task AppendActivityAsync(
        InterviewContentBatchRow row,
        string text,
        CancellationToken cancellationToken
    ) => Transcript(row).AppendAsync("activity", text, null, clock.GetUtcNow(), cancellationToken);

    private async Task PrepareTurnAsync(
        InterviewContentBatchRow row,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        await Transcript(row)
            .AppendAsync("instruction", instruction, null, clock.GetUtcNow(), cancellationToken);
        await AppendActivityAsync(row, "preparing", cancellationToken);
        await AppendActivityAsync(row, "drafting", cancellationToken);
    }

    private async Task FinishTurnAsync(
        InterviewContentBatchRow row,
        CancellationToken cancellationToken
    )
    {
        await Transcript(row)
            .AppendAsync(
                "proposal",
                "proposal",
                row.Proposal,
                clock.GetUtcNow(),
                cancellationToken
            );
        await AppendActivityAsync(row, "review", cancellationToken);
        await SaveCompletionAsync(row, cancellationToken);
    }

    private async Task SaveCompletionAsync(
        InterviewContentBatchRow row,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await criteria.GetRevisionAsync(row.CriterionSlug, row.Revision, cancellationToken);
        row.Version++;
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<InterviewContentBatch> GetDetailAsync(
        InterviewContentBatchRow row,
        CancellationToken cancellationToken
    )
    {
        await criteria.GetRevisionAsync(row.CriterionSlug, row.Revision, cancellationToken);
        var isStale = row.Status == "review" && await IsSourceStaleAsync(row, cancellationToken);
        var created = await InterviewContentQueries
            .Current(db, authorization.CurrentUserId)
            .Where(item => row.CreatedSlugs.Contains(item.Slug))
            .Select(item => new InterviewContentCreatedDraft(item.Slug, item.Name))
            .ToArrayAsync(cancellationToken);
        return new(
            row.Id,
            row.Version,
            row.CriterionSlug,
            row.Revision,
            row.Kind,
            row.Count,
            row.Notes,
            row.Status,
            row.Proposal,
            await Transcript(row).ReadAllAsync(cancellationToken),
            row.CreatedSlugs.Select(slug => created.Single(item => item.Slug == slug)).ToArray(),
            isStale
        )
        {
            TechnologyContext = row.TechnologyContext,
        };
    }

    // Reading retained work must not require admitting a new model request. An oversized library
    // prevents fresh inference, but still permits inspection and discard of the saved proposal.
    private async Task<bool> IsSourceStaleAsync(
        InterviewContentBatchRow row,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var selected = await sources.ResolveAsync(SourceDraft(row), cancellationToken);
            var context = await library.ReadAsync(selected, null, cancellationToken);
            return row.InputSourceVersion
                != InterviewContentLibraryContext.Version(selected, context);
        }
        catch (HiringValidationException error)
            when (error.Code == "hiring.assistance.input-too-long")
        {
            return true;
        }
    }

    private async Task RunProposalAsync(
        InterviewContentBatchRow row,
        string instruction,
        Func<Task> run,
        CancellationToken cancellationToken
    )
    {
        var previousCheckpoint = row.CheckpointId;
        try
        {
            await run();
        }
        catch (Exception error)
            when (error is AuthoringUnavailableException or InferenceAllowanceException)
        {
            var transaction = db.Database.CurrentTransaction!;
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            await authorization.EnsureCanMaintainContentAsync(cancellationToken);
            await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
            InterviewContentBatchRow retained;
            if (previousCheckpoint is null)
            {
                retained = new()
                {
                    OrganizationId = row.OrganizationId,
                    Id = row.Id,
                    OwnerId = row.OwnerId,
                    CriterionSlug = row.CriterionSlug,
                    Revision = row.Revision,
                    Kind = row.Kind,
                    Count = row.Count,
                    Notes = row.Notes,
                    TechnologyContext = row.TechnologyContext,
                    WorkflowVersion = row.WorkflowVersion,
                    Model = row.Model,
                    Deployment = row.Deployment,
                    InputSourceVersion = row.InputSourceVersion,
                    Status = "failed",
                    UpdatedAt = clock.GetUtcNow(),
                };
                db.InterviewContentBatches.Add(retained);
            }
            else
            {
                retained = await GetOwnedForUpdateAsync(row.Id, row.Version, cancellationToken);
                retained.Version++;
                retained.UpdatedAt = clock.GetUtcNow();
            }

            await Transcript(retained)
                .AppendAsync(
                    "instruction",
                    instruction,
                    null,
                    clock.GetUtcNow(),
                    cancellationToken
                );
            await AppendActivityAsync(retained, "failed", cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await failure.CommitAsync(cancellationToken);
            throw;
        }
    }
}
