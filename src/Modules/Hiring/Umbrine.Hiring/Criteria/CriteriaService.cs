using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria;

internal sealed class CriteriaService(
    HiringDbContext db,
    ICriterionDefaults defaults,
    CriterionAuthorization authorization,
    CriterionAudit audit,
    TimeProvider clock
) : ICriteriaService, ICriterionAuthoring
{
    public async Task<PagedResult<CriterionSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var offset = page.Offset;
        var query = CriteriaQueries.Current(db);
        query = CriteriaFilters.Apply(query, search, state);
        var total = await query.CountAsync(cancellationToken);
        var ordered = sort switch
        {
            null or "" or "name" => descending
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name),
            "published" => descending
                ? query.OrderByDescending(x => x.PublishedRevision)
                : query.OrderBy(x => x.PublishedRevision),
            _ => throw new HiringValidationException("collection.sort.invalid"),
        };
        var items = await ordered
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new CriterionSummary(x.Slug, x.Name, x.HasDraft, x.PublishedRevision))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, total);
    }

    public async Task<CriterionDetail> CreateAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var criterion = AssessmentCriterion.Create(db.RequiredOrganization, clock.GetUtcNow());
        var content = new CriterionDraft(
            "",
            "",
            (await defaults.GetAsync(cancellationToken))
                .Levels.Select(x => new RubricLevelDraft(x.Key, x.Label, ""))
                .ToArray()
        );
        var revision = CriterionRevisionRow.Create(criterion, 1, content, "");
        db.Criteria.Add(criterion);
        db.Revisions.Add(revision);
        audit.StageRevisionChange(criterion, "criterion.created", revision);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetCriterionDetailAsync(criterion, cancellationToken);
    }

    public async Task<CriterionDetail> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        return await GetCriterionDetailAsync(
            await GetRequiredCriterionAsync(slug, cancellationToken),
            cancellationToken
        );
    }

    public async Task<CriterionRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var criterion = await GetRequiredCriterionAsync(slug, cancellationToken);
        var revision =
            await db
                .Revisions.AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.CriterionId == criterion.Id && x.Number == number,
                    cancellationToken
                )
            ?? throw new CriterionNotFoundException();
        return revision.ToDetail();
    }

    public Task<CriterionDetail> SaveDraftAsync(
        string slug,
        SaveCriterionDraft request,
        CancellationToken cancellationToken
    ) =>
        ExecuteDraftChangeAsync(
            slug,
            request.ExpectedVersion,
            (criterion, revision) => criterion.Save(revision, request.Content, request.Context),
            "criterion.draft-saved",
            cancellationToken
        );

    public Task<CriterionDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    ) =>
        ExecuteDraftChangeAsync(
            slug,
            expectedVersion,
            (criterion, revision) => criterion.Publish(revision),
            "criterion.published",
            cancellationToken
        );

    public async Task<CriterionDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var criterion = await GetRequiredCriterionAsync(slug, cancellationToken);
        criterion.EnsureVersionMatches(expectedVersion);
        var published =
            await db.Revisions.SingleOrDefaultAsync(
                x => x.CriterionId == criterion.Id && x.Number == criterion.PublishedNumber,
                cancellationToken
            ) ?? throw new HiringConflictException();
        var revision = criterion.Revise(published, published.ToDraft());
        db.Revisions.Add(revision);
        audit.StageRevisionChange(criterion, "criterion.revision-started", revision);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetCriterionDetailAsync(criterion, cancellationToken);
    }

    public async Task<CriterionAuthoringTarget> GetTargetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        var criterion = await GetRequiredCriterionAsync(slug, cancellationToken);
        var draft = criterion.DraftNumber is null
            ? null
            : await GetCurrentDraftAsync(criterion, cancellationToken);
        return new(criterion, draft);
    }

    public async Task<CriterionDetail> ApplyProposalAsync(
        CriterionAuthoringTarget target,
        CriterionDraft proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Criterion proposal adoption requires the caller's transaction."
            );
        var revision = target.CurrentDraft ?? throw new HiringConflictException();
        target.Criterion.Save(revision, proposal, revision.Context);
        audit.StageRevisionChange(
            target.Criterion,
            "criterion.proposal-applied",
            revision,
            conversationId
        );
        await SaveChangesAsync(cancellationToken);
        return await GetCriterionDetailAsync(target.Criterion, cancellationToken);
    }

    public async Task<PagedResult<CriterionHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var offset = page.Offset;
        var criterion = await GetRequiredCriterionAsync(slug, cancellationToken);
        var key = criterion.Id.ToString("D");
        var query = db.Set<AuditRecord>().AsNoTracking().Where(x => x.SubjectKey == key);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(x => new CriterionHistoryEntry(
                    x.Id,
                    x.OccurredAt,
                    x.ActorKey!,
                    x.Action,
                    x.SchemaVersion,
                    x.Details
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }

    private async Task<AssessmentCriterion> GetRequiredCriterionAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.Criteria.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new CriterionNotFoundException();

    private async Task<CriterionRevisionRow> GetCurrentDraftAsync(
        AssessmentCriterion criterion,
        CancellationToken cancellationToken
    ) =>
        await db.Revisions.SingleOrDefaultAsync(
            x => x.CriterionId == criterion.Id && x.Number == criterion.DraftNumber,
            cancellationToken
        ) ?? throw new HiringConflictException();

    private async Task<CriterionDetail> ExecuteDraftChangeAsync(
        string slug,
        long expected,
        Action<AssessmentCriterion, CriterionRevisionRow> change,
        string action,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var criterion = await GetRequiredCriterionAsync(slug, cancellationToken);
        criterion.EnsureVersionMatches(expected);
        var revision = await GetCurrentDraftAsync(criterion, cancellationToken);
        change(criterion, revision);
        audit.StageRevisionChange(criterion, action, revision);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetCriterionDetailAsync(criterion, cancellationToken);
    }

    private async Task<CriterionDetail> GetCriterionDetailAsync(
        AssessmentCriterion criterion,
        CancellationToken cancellationToken
    )
    {
        var revisions = await db
            .Revisions.AsNoTracking()
            .Where(x => x.CriterionId == criterion.Id)
            .OrderByDescending(x => x.Number)
            .ToArrayAsync(cancellationToken);
        var publicationTimes = await CriteriaQueries.PublicationTimesAsync(
            db,
            criterion.Id,
            cancellationToken
        );
        return new(
            criterion.Id,
            criterion.Slug,
            criterion.Version,
            revisions.SingleOrDefault(x => x.Number == criterion.DraftNumber)?.ToDetail(),
            revisions.SingleOrDefault(x => x.Number == criterion.PublishedNumber)?.ToDetail(),
            revisions
                .Where(x => x.IsPublished)
                .Select(x => new PublishedCriterionRevision(
                    x.Number,
                    x.Name,
                    publicationTimes.TryGetValue(x.Number, out var publishedAt) ? publishedAt : null
                ))
                .ToArray()
        )
        {
            DraftUpdatedAt = criterion.DraftNumber is null
                ? null
                : await CriteriaQueries.LastChangeTimeAsync(db, criterion.Id, cancellationToken),
        };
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
