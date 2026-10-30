using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.OpeningTypes;

internal sealed class OpeningTypesService(
    HiringDbContext db,
    IBusinessPermissions permissions,
    HiringAccess criteriaAccess,
    IActorContextAccessor actors,
    TimeProvider clock
) : IOpeningTypesService
{
    private async Task RequireAsync(bool maintain, CancellationToken token)
    {
        if (await permissions.IsAllowedAsync(OpeningTypePermissions.Maintain, token))
            return;
        if (!maintain && await permissions.IsAllowedAsync(OpeningTypePermissions.View, token))
            return;
        throw new AccessDeniedException();
    }

    public async Task<PagedResult<OpeningTypeSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken token
    )
    {
        await RequireAsync(false, token);
        var offset = page.Offset;
        var query = OpeningTypesFilters.Apply(OpeningTypesQueries.Current(db), search, state);
        var count = await query.CountAsync(token);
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
            .Select(x => new OpeningTypeSummary(x.Slug, x.Name, x.HasDraft, x.PublishedRevision))
            .ToArrayAsync(token);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<OpeningTypeDetail> CreateAsync(CancellationToken token)
    {
        await RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var type = OpeningType.Create(db.RequiredOrganization, clock.GetUtcNow());
        var revision = OpeningTypeRevisionRow.Create(type, 1, new("", "", "", []));
        db.OpeningTypes.Add(type);
        db.OpeningTypeRevisions.Add(revision);
        await StageHistory(type, revision, "opening-type.created", token);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(type, token);
    }

    public async Task<OpeningTypeDetail> GetAsync(string slug, CancellationToken token)
    {
        await RequireAsync(false, token);
        return await Detail(await Find(slug, token), token);
    }

    public async Task<OpeningTypeRevision> RevisionAsync(
        string slug,
        int number,
        CancellationToken token
    )
    {
        await RequireAsync(false, token);
        var type = await Find(slug, token);
        return await Resolve(
            await db
                .OpeningTypeRevisions.AsNoTracking()
                .Include(x => x.Criteria)
                .SingleOrDefaultAsync(x => x.OpeningTypeId == type.Id && x.Number == number, token)
                ?? throw new OpeningTypeNotFoundException(),
            token
        );
    }

    public async Task<OpeningTypeDetail> SaveAsync(
        string slug,
        SaveOpeningTypeDraft request,
        CancellationToken token
    )
    {
        await RequireAsync(true, token);
        OpeningTypeRevisionRow.Validate(request.Content);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var type = await Find(slug, token);
        type.Check(request.ExpectedVersion);
        var revision = await Draft(type, token);
        type.Save(revision, request.Content);
        await SelectCriteria(revision, request.Content.Criteria, token);
        await StageHistory(type, revision, "opening-type.draft-saved", token);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(type, token);
    }

    public async Task<OpeningTypeDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken token
    )
    {
        await RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var type = await Find(slug, token);
        type.Check(expectedVersion);
        var revision = await Draft(type, token);
        var resolved = await Resolve(revision, token);
        type.Publish(revision, resolved.Criteria, clock.GetUtcNow());
        await StageHistory(type, revision, "opening-type.published", token);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(type, token);
    }

    public async Task<OpeningTypeDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken token
    )
    {
        await RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var type = await Find(slug, token);
        type.Check(expectedVersion);
        var published =
            await db
                .OpeningTypeRevisions.Include(x => x.Criteria)
                .SingleOrDefaultAsync(
                    x => x.OpeningTypeId == type.Id && x.Number == type.PublishedNumber,
                    token
                )
            ?? throw new HiringConflictException();
        var revision = type.Revise(published);
        await SelectCriteria(revision, published.Content().Criteria, token);
        db.OpeningTypeRevisions.Add(revision);
        await StageHistory(type, revision, "opening-type.revision-started", token);
        await SaveChanges(token);
        await transaction.CommitAsync(token);
        return await Detail(type, token);
    }

    public async Task<PagedResult<OpeningTypeHistoryEntry>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken token
    )
    {
        await RequireAsync(false, token);
        // Snapshots can contain linked rubric content; preserve that source's read boundary.
        await criteriaAccess.RequireAsync(false, token);
        var offset = page.Offset;
        var type = await Find(slug, token);
        var key = type.Id.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectKey == key && x.SubjectType == "opening-type");
        var count = await query.CountAsync(token);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(token);
        return new(
            rows.Select(x => new OpeningTypeHistoryEntry(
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

    private async Task SelectCriteria(
        OpeningTypeRevisionRow revision,
        IReadOnlyList<OpeningTypeCriterionReference> references,
        CancellationToken token
    )
    {
        if (references.Count > 0 || revision.Criteria.Count > 0)
            await criteriaAccess.RequireAsync(false, token);
        var slugs = references.Select(x => x.CriterionSlug).ToArray();
        var criteria = await db
            .Criteria.AsNoTracking()
            .Where(x => slugs.Contains(x.Slug))
            .ToArrayAsync(token);
        var ids = criteria.Select(x => x.Id).ToArray();
        var numbers = references.Select(x => x.Revision).Distinct().ToArray();
        var revisions = await db
            .Revisions.AsNoTracking()
            .Where(x => ids.Contains(x.CriterionId) && numbers.Contains(x.Number))
            .Select(x => new { x.CriterionId, x.Number })
            .ToArrayAsync(token);
        if (
            references.Any(x =>
                !criteria.Any(c =>
                    c.Slug == x.CriterionSlug
                    && revisions.Any(r => r.CriterionId == c.Id && r.Number == x.Revision)
                )
            )
        )
            throw new HiringValidationException("hiring.opening-type.references");

        foreach (
            var removed in revision.Criteria.Where(x => !slugs.Contains(x.CriterionSlug)).ToArray()
        )
        {
            db.OpeningTypeCriteria.Remove(removed);
            revision.Criteria.Remove(removed);
        }

        for (var position = 0; position < references.Count; position++)
        {
            var reference = references[position];
            var existing = revision.Criteria.SingleOrDefault(x =>
                x.CriterionSlug == reference.CriterionSlug
            );
            if (existing is not null)
                existing.Select(reference.Revision, position);
            else
                revision.Criteria.Add(
                    OpeningTypeCriterionRow.Create(
                        revision,
                        criteria.Single(x => x.Slug == reference.CriterionSlug).Id,
                        reference,
                        position
                    )
                );
        }
    }

    private async Task<OpeningTypeRevision> Resolve(
        OpeningTypeRevisionRow revision,
        CancellationToken token
    )
    {
        if (revision.Criteria.Count > 0)
            await criteriaAccess.RequireAsync(false, token);
        var ids = revision.Criteria.Select(x => x.CriterionId).ToArray();
        var numbers = revision.Criteria.Select(x => x.CriterionRevision).Distinct().ToArray();
        var rows = await db
            .Revisions.AsNoTracking()
            .Where(x => ids.Contains(x.CriterionId) && numbers.Contains(x.Number))
            .ToArrayAsync(token);
        var resolved = revision
            .Criteria.OrderBy(x => x.Position)
            .Select(x =>
            {
                var criterion = rows.Single(r =>
                    r.CriterionId == x.CriterionId && r.Number == x.CriterionRevision
                );
                return new OpeningTypeCriterion(
                    x.CriterionSlug,
                    x.CriterionRevision,
                    criterion.IsPublished,
                    criterion.Content
                );
            })
            .ToArray();
        return new(revision.Number, revision.Content(), revision.PublishedAt is not null, resolved);
    }

    private async Task<OpeningTypeDetail> Detail(OpeningType type, CancellationToken token)
    {
        var revisions = await db
            .OpeningTypeRevisions.AsNoTracking()
            .Include(x => x.Criteria)
            .Where(x => x.OpeningTypeId == type.Id)
            .OrderByDescending(x => x.Number)
            .ToArrayAsync(token);
        var draft = revisions.SingleOrDefault(x => x.Number == type.DraftNumber);
        var published = revisions.SingleOrDefault(x => x.Number == type.PublishedNumber);
        return new(
            type.Slug,
            type.Version,
            draft is null ? null : await Resolve(draft, token),
            published is null ? null : await Resolve(published, token),
            revisions
                .Where(x => x.PublishedAt is not null)
                .Select(x => new PublishedOpeningTypeRevision(
                    x.Number,
                    x.Name,
                    x.PublishedAt!.Value
                ))
                .ToArray()
        );
    }

    private async Task<OpeningType> Find(string slug, CancellationToken token) =>
        await db.OpeningTypes.SingleOrDefaultAsync(x => x.Slug == slug, token)
        ?? throw new OpeningTypeNotFoundException();

    private async Task<OpeningTypeRevisionRow> Draft(OpeningType type, CancellationToken token) =>
        await db
            .OpeningTypeRevisions.Include(x => x.Criteria)
            .SingleOrDefaultAsync(
                x => x.OpeningTypeId == type.Id && x.Number == type.DraftNumber,
                token
            )
        ?? throw new HiringConflictException();

    private async Task StageHistory(
        OpeningType type,
        OpeningTypeRevisionRow revision,
        string action,
        CancellationToken token
    )
    {
        var now = clock.GetUtcNow();
        var snapshot = await Resolve(revision, token);
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                "opening-type",
                type.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(new { type.Version, Revision = snapshot }),
                tenantKey: type.OrganizationId.ToString("D")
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
