using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria;

internal sealed class CriteriaService(
    HiringDbContext db,
    CriterionDefaults defaults,
    HiringAccess access,
    IActorContextAccessor actors,
    TimeProvider clock
) : ICriteriaService
{
    public async Task<PagedResult<CriterionSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken token
    )
    {
        await access.RequireAsync(false, token);
        var offset = page.Offset;
        var query = CriteriaQueries.Current(db);
        query = CriteriaFilters.Apply(query, search, state);
        var total = await query.CountAsync(token);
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
            .ToArrayAsync(token);
        return new(items, page.PageIndex, page.PageSize, total);
    }

    public async Task<CriterionDetail> CreateAsync(CancellationToken token)
    {
        await access.RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var criterion = AssessmentCriterion.Create(db.RequiredOrganization, clock.GetUtcNow());
        var content = new CriterionDraft(
            "",
            "",
            (await defaults.ReadAsync(token))
                .Levels.Select(x => new RubricLevelDraft(x.Key, x.Label, ""))
                .ToArray()
        );
        var revision = CriterionRevisionRow.Create(criterion, 1, content, "");
        db.Criteria.Add(criterion);
        db.Revisions.Add(revision);
        StageHistoryEntry(criterion, "criterion.created", revision);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(criterion, token);
    }

    public async Task<CriterionDetail> GetAsync(string slug, CancellationToken token)
    {
        await access.RequireAsync(false, token);
        return await Detail(await Find(slug, token), token);
    }

    public async Task<CriterionRevision> RevisionAsync(
        string slug,
        int number,
        CancellationToken token
    )
    {
        await access.RequireAsync(false, token);
        var criterion = await Find(slug, token);
        var revision =
            await db
                .Revisions.AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.CriterionId == criterion.Id && x.Number == number,
                    token
                )
            ?? throw new CriterionNotFoundException();
        return revision.Detail();
    }

    public Task<CriterionDetail> SaveAsync(
        string slug,
        SaveCriterionDraft request,
        CancellationToken token
    ) =>
        Change(
            slug,
            request.ExpectedVersion,
            (criterion, revision) => criterion.Save(revision, request.Content, request.Context),
            "criterion.draft-saved",
            token
        );

    public Task<CriterionDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken token
    ) =>
        Change(
            slug,
            expectedVersion,
            (criterion, revision) => criterion.Publish(revision),
            "criterion.published",
            token
        );

    public async Task<CriterionDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var criterion = await Find(slug, token);
        criterion.Check(expectedVersion);
        var published =
            await db.Revisions.SingleOrDefaultAsync(
                x => x.CriterionId == criterion.Id && x.Number == criterion.PublishedNumber,
                token
            ) ?? throw new HiringConflictException();
        var revision = criterion.Revise(published);
        db.Revisions.Add(revision);
        StageHistoryEntry(criterion, "criterion.revision-started", revision);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(criterion, token);
    }

    internal async Task<CriterionDetail> AdoptAsync(
        AssessmentCriterion criterion,
        CriterionDraft proposal,
        Guid conversationId,
        CancellationToken token
    )
    {
        var revision = await Draft(criterion, token);
        criterion.Save(revision, proposal, revision.Context);
        StageHistoryEntry(criterion, "criterion.proposal-applied", revision, conversationId);
        await SaveChanges(token);
        return await Detail(criterion, token);
    }

    public async Task<PagedResult<CriterionHistoryEntry>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken token
    )
    {
        await access.RequireAsync(false, token);
        var offset = page.Offset;
        var criterion = await Find(slug, token);
        var key = criterion.Id.ToString("D");
        var query = db.Set<AuditRecord>().AsNoTracking().Where(x => x.SubjectKey == key);
        var count = await query.CountAsync(token);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(token);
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

    internal async Task<AssessmentCriterion> Find(string slug, CancellationToken token) =>
        await db.Criteria.SingleOrDefaultAsync(x => x.Slug == slug, token)
        ?? throw new CriterionNotFoundException();

    internal async Task<CriterionRevisionRow> Draft(
        AssessmentCriterion criterion,
        CancellationToken token
    ) =>
        await db.Revisions.SingleOrDefaultAsync(
            x => x.CriterionId == criterion.Id && x.Number == criterion.DraftNumber,
            token
        ) ?? throw new HiringConflictException();

    private async Task<CriterionDetail> Change(
        string slug,
        long expected,
        Action<AssessmentCriterion, CriterionRevisionRow> change,
        string action,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var criterion = await Find(slug, token);
        criterion.Check(expected);
        var revision = await Draft(criterion, token);
        change(criterion, revision);
        StageHistoryEntry(criterion, action, revision);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(criterion, token);
    }

    private async Task<CriterionDetail> Detail(
        AssessmentCriterion criterion,
        CancellationToken token
    )
    {
        var revisions = await db
            .Revisions.AsNoTracking()
            .Where(x => x.CriterionId == criterion.Id)
            .OrderByDescending(x => x.Number)
            .ToArrayAsync(token);
        var publicationTimes = await CriteriaQueries.PublicationTimesAsync(db, criterion.Id, token);
        return new(
            criterion.Id,
            criterion.Slug,
            criterion.Version,
            revisions.SingleOrDefault(x => x.Number == criterion.DraftNumber)?.Detail(),
            revisions.SingleOrDefault(x => x.Number == criterion.PublishedNumber)?.Detail(),
            revisions
                .Where(x => x.IsPublished)
                .Select(x => new PublishedCriterionRevision(
                    x.Number,
                    x.Name,
                    publicationTimes.TryGetValue(x.Number, out var publishedAt) ? publishedAt : null
                ))
                .ToArray()
        );
    }

    private void StageHistoryEntry(
        AssessmentCriterion criterion,
        string action,
        CriterionRevisionRow revision,
        Guid? proposalSource = null
    )
    {
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                "criterion",
                criterion.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new
                    {
                        criterion.Version,
                        Revision = revision.Detail(),
                        ProposalSource = proposalSource,
                    }
                ),
                tenantKey: criterion.OrganizationId.ToString("D")
            )
        );
    }

    private async Task SaveChanges(CancellationToken token)
    {
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
    }
}
