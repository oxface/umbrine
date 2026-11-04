using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent;

internal sealed partial class InterviewContentService(
    HiringDbContext db,
    InterviewContentAuthorization authorization,
    CriterionAuthorization criterionAuthorization,
    ICriteriaService criteria,
    InterviewContentSources sources,
    InterviewContentLibraryLocks libraryLocks,
    IActorContextAccessor actors,
    TimeProvider clock
) : IInterviewContentService, IInterviewContentAuthoring
{
    public async Task<PagedResult<InterviewContentSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        InterviewContentKind? kind,
        string? sort,
        bool descending,
        CancellationToken cancellationToken,
        string? criterionSlug = null
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var offset = page.Offset;
        var query = InterviewContentFilters.Apply(
            InterviewContentQueries.Current(db, authorization.CurrentUserId, criterionSlug),
            search,
            state,
            kind
        );
        var count = await query.CountAsync(cancellationToken);
        var ordered = sort switch
        {
            null or "" or "name" => descending
                ? query.OrderByDescending(item => item.Name)
                : query.OrderBy(item => item.Name),
            "published" => descending
                ? query.OrderByDescending(item => item.PublishedRevision)
                : query.OrderBy(item => item.PublishedRevision),
            _ => throw new HiringValidationException("collection.sort.invalid"),
        };
        var items = await ordered
            .ThenBy(item => item.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(item => new InterviewContentSummary(
                item.Slug,
                item.Name,
                item.Kind,
                item.HasDraft,
                item.PublishedRevision,
                item.IsArchived
            ))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<InterviewContentRemoval> RemoveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var item = await GetRequiredItemAsync(slug, cancellationToken);
        item.EnsureVersionMatches(expectedVersion);
        var revisions = await db
            .InterviewContentRevisions.Where(x => x.ItemId == item.Id)
            .ToArrayAsync(cancellationToken);
        // Published snapshots and durable authoring references are retained. Future plan references must also block deletion.
        var retained =
            item.PublishedNumber is not null
            || await db.InterviewContentConversations.AnyAsync(
                x => x.ItemId == item.Id,
                cancellationToken
            )
            || await db.InterviewContentBatches.AnyAsync(
                x => x.CreatedSlugs.Contains(item.Slug),
                cancellationToken
            );
        var revision = revisions.Single(x =>
            x.Number == (item.DraftNumber ?? item.PublishedNumber)
        );
        if (retained)
        {
            item.Archive();
            StageHistory(item, revision, "interview-content.archived");
        }
        else
        {
            StageHistory(item, revision, "interview-content.deleted");
            db.InterviewContentRevisions.RemoveRange(revisions);
            db.InterviewContent.Remove(item);
        }

        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(
            retained ? InterviewContentRemovalKind.Archived : InterviewContentRemovalKind.Deleted
        );
    }

    public async Task<InterviewContentDetail> RestoreAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var item = await GetRequiredItemAsync(slug, cancellationToken);
        item.EnsureVersionMatches(expectedVersion);
        if (!item.IsArchived)
            throw new HiringConflictException();
        item.Restore();
        var revision = await db.InterviewContentRevisions.SingleAsync(
            x => x.ItemId == item.Id && x.Number == (item.DraftNumber ?? item.PublishedNumber),
            cancellationToken
        );
        StageHistory(item, revision, "interview-content.restored");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(item, cancellationToken);
    }

    public async Task<InterviewContentDetail> CreateAsync(
        InterviewContentKind kind,
        CancellationToken cancellationToken,
        InterviewCriterionReference? criterion = null
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var content = new InterviewContentDraft(
            kind,
            new("", "", "", "", "", ""),
            criterion is null ? [] : [criterion]
        );
        InterviewContentRules.ValidateDraft(content, "");
        await sources.ResolveAsync(content, cancellationToken);
        var item = InterviewContentItem.Create(db.RequiredOrganization, clock.GetUtcNow());
        var revision = InterviewContentRevisionRow.Create(item, 1, content, "");
        db.InterviewContent.Add(item);
        db.InterviewContentRevisions.Add(revision);
        StageHistory(item, revision, "interview-content.created");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(item, cancellationToken);
    }

    public async Task<InterviewContentDetail> GetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        return await GetDetailAsync(
            await GetRequiredItemAsync(slug, cancellationToken),
            cancellationToken
        );
    }

    public async Task<InterviewContentRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var item = await GetRequiredItemAsync(slug, cancellationToken);
        var revision =
            await db
                .InterviewContentRevisions.AsNoTracking()
                .SingleOrDefaultAsync(
                    row => row.ItemId == item.Id && row.Number == number,
                    cancellationToken
                )
            ?? throw new InterviewContentNotFoundException();
        await sources.ResolveAsync(revision.ToDraft(), cancellationToken);
        return revision.ToDetail();
    }

    public async Task<InterviewContentDetail> SaveDraftAsync(
        string slug,
        SaveInterviewContentDraft request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        InterviewContentRules.ValidateDraft(request.Content, request.Context);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var target = await GetTargetAsync(slug, cancellationToken);
        target.Item.EnsureVersionMatches(request.ExpectedVersion);
        await sources.ResolveAsync(request.Content, cancellationToken);
        target.Item.Save(
            target.CurrentDraft ?? throw new HiringConflictException(),
            request.Content,
            request.Context
        );
        StageHistory(target.Item, target.CurrentDraft!, "interview-content.draft-saved");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(target.Item, cancellationToken);
    }

    public async Task<InterviewContentDetail> PublishAsync(
        string slug,
        PublishInterviewContent request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var target = await GetTargetAsync(slug, cancellationToken);
        target.Item.EnsureVersionMatches(request.ExpectedVersion);
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        await sources.LockAsync(revision.ToDraft(), cancellationToken);
        var selected = await sources.ResolveAsync(revision.ToDraft(), cancellationToken);
        if (InterviewContentSources.Version(selected) != request.ExpectedSourceVersion)
            throw new HiringConflictException();
        InterviewContentSources.EnsurePublishable(selected);
        target.Item.Publish(revision, clock.GetUtcNow());
        StageHistory(target.Item, revision, "interview-content.published");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(target.Item, cancellationToken);
    }

    public async Task<InterviewContentDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var item = await GetRequiredItemAsync(slug, cancellationToken);
        item.EnsureVersionMatches(expectedVersion);
        var published =
            await db.InterviewContentRevisions.SingleOrDefaultAsync(
                row => row.ItemId == item.Id && row.Number == item.PublishedNumber,
                cancellationToken
            ) ?? throw new HiringConflictException();
        var revision = item.Revise(published, published.ToDraft());
        db.InterviewContentRevisions.Add(revision);
        StageHistory(item, revision, "interview-content.revision-started");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetDetailAsync(item, cancellationToken);
    }

    public async Task<InterviewContentAuthoringTarget> GetTargetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        var item = await GetRequiredItemAsync(slug, cancellationToken);
        return new(
            item,
            await db.InterviewContentRevisions.SingleOrDefaultAsync(
                row => row.ItemId == item.Id && row.Number == item.DraftNumber,
                cancellationToken
            )
        );
    }

    public async Task<InterviewContentDetail> CreateDraftFromProposalAsync(
        InterviewContentKind kind,
        InterviewContentProposal proposal,
        string notes,
        Guid batchId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Bulk draft adoption requires the caller's transaction."
            );
        var content = new InterviewContentDraft(kind, proposal.Text, proposal.Criteria);
        InterviewContentRules.ValidateProposal(
            proposal,
            await sources.ResolveAsync(content, cancellationToken)
        );
        var item = InterviewContentItem.Create(db.RequiredOrganization, clock.GetUtcNow());
        var revision = InterviewContentRevisionRow.Create(item, 1, content, notes);
        db.InterviewContent.Add(item);
        db.InterviewContentRevisions.Add(revision);
        StageHistory(item, revision, "interview-content.proposal-applied", batchId);
        await SaveChangesAsync(cancellationToken);
        return await GetDetailAsync(item, cancellationToken);
    }

    public async Task<InterviewContentDetail> ApplyProposalAsync(
        InterviewContentAuthoringTarget target,
        InterviewContentProposal proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Content adoption requires the caller's transaction."
            );
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        InterviewContentRules.ValidateProposal(
            proposal,
            await sources.ResolveAsync(revision.ToDraft(), cancellationToken)
        );
        target.Item.Save(
            revision,
            revision.ToDraft() with
            {
                Text = proposal.Text,
                Criteria = proposal.Criteria,
            },
            revision.Context
        );
        StageHistory(target.Item, revision, "interview-content.proposal-applied", conversationId);
        await SaveChangesAsync(cancellationToken);
        return await GetDetailAsync(target.Item, cancellationToken);
    }

    public async Task<PagedResult<InterviewContentHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var offset = page.Offset;
        var item = await GetRequiredItemAsync(slug, cancellationToken);
        var key = item.Id.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row => row.SubjectType == "interview-content" && row.SubjectKey == key);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(row => row.OccurredAt)
            .ThenByDescending(row => row.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(row => new InterviewContentHistoryEntry(
                    row.Id,
                    row.OccurredAt,
                    row.ActorKey!,
                    row.Action,
                    row.SchemaVersion,
                    row.Details
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }

    private async Task<InterviewContentItem> GetRequiredItemAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.InterviewContent.SingleOrDefaultAsync(item => item.Slug == slug, cancellationToken)
        ?? throw new InterviewContentNotFoundException();

    private async Task<InterviewContentDetail> GetDetailAsync(
        InterviewContentItem item,
        CancellationToken cancellationToken
    )
    {
        var revisions = await db
            .InterviewContentRevisions.AsNoTracking()
            .Where(row => row.ItemId == item.Id)
            .OrderByDescending(row => row.Number)
            .ToArrayAsync(cancellationToken);
        var draft = revisions.SingleOrDefault(row => row.Number == item.DraftNumber);
        var published = revisions.SingleOrDefault(row => row.Number == item.PublishedNumber);
        var selected = await sources.ResolveAsync(
            (draft ?? published)!.ToDraft(),
            cancellationToken
        );
        return new(
            item.Id,
            item.Slug,
            item.Version,
            draft?.ToDetail(),
            published?.ToDetail(),
            revisions
                .Where(row => row.IsPublished)
                .Select(row => new PublishedInterviewContentRevision(
                    row.Number,
                    row.Text.Name,
                    row.PublishedAt
                ))
                .ToArray(),
            InterviewContentSources.Version(selected),
            selected,
            item.IsArchived,
            await db.InterviewContentExclusions.AnyAsync(
                x => x.OwnerId == authorization.CurrentUserId && x.ItemId == item.Id,
                cancellationToken
            )
        );
    }

    private void StageHistory(
        InterviewContentItem item,
        InterviewContentRevisionRow revision,
        string action,
        Guid? conversation = null
    )
    {
        var at = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(at),
                at,
                actors.Current,
                "hiring",
                action,
                "interview-content",
                item.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new { Revision = revision.ToDetail(), ProposalSource = conversation }
                ),
                tenantKey: db.RequiredOrganizationKey
            )
        );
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
}
