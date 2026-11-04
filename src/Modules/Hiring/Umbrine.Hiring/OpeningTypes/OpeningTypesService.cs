using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.OpeningTypes;

internal sealed class OpeningTypesService(
    HiringDbContext db,
    OpeningTypeAuthorization authorization,
    CriterionAuthorization criterionAuthorization,
    IActorContextAccessor actors,
    TimeProvider clock
) : IOpeningTypesService, IOpeningTypeAuthoring
{
    public async Task<PagedResult<OpeningTypeSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningTypesAsync(cancellationToken);
        var offset = page.Offset;
        var query = OpeningTypesFilters.Apply(OpeningTypesQueries.Current(db), search, state);
        var count = await query.CountAsync(cancellationToken);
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
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<OpeningTypeDetail> CreateAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var type = OpeningType.Create(db.RequiredOrganization, clock.GetUtcNow());
        var revision = OpeningTypeRevisionRow.Create(type, 1, new("", "", "", []));
        db.OpeningTypes.Add(type);
        db.OpeningTypeRevisions.Add(revision);
        await StageRevisionHistoryAsync(type, revision, "opening-type.created", cancellationToken);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetOpeningTypeDetailAsync(type, cancellationToken);
    }

    public async Task<OpeningTypeDetail> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewOpeningTypesAsync(cancellationToken);
        return await GetOpeningTypeDetailAsync(
            await GetRequiredOpeningTypeAsync(slug, cancellationToken),
            cancellationToken
        );
    }

    public async Task<OpeningTypeRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningTypesAsync(cancellationToken);
        var type = await GetRequiredOpeningTypeAsync(slug, cancellationToken);
        return await ResolveRevisionAsync(
            await db
                .OpeningTypeRevisions.AsNoTracking()
                .Include(x => x.Criteria)
                .SingleOrDefaultAsync(
                    x => x.OpeningTypeId == type.Id && x.Number == number,
                    cancellationToken
                )
                ?? throw new OpeningTypeNotFoundException(),
            cancellationToken
        );
    }

    public async Task<OpeningTypeDetail> SaveDraftAsync(
        string slug,
        SaveOpeningTypeDraft request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        OpeningTypeRevisionRow.Validate(request.Content);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var type = await GetRequiredOpeningTypeAsync(slug, cancellationToken);
        type.EnsureVersionMatches(request.ExpectedVersion);
        var revision = await GetCurrentDraftAsync(type, cancellationToken);
        type.Save(revision, request.Content);
        await SelectCriterionRevisionsAsync(
            revision,
            request.Content.Criteria.ToArray(),
            cancellationToken
        );
        await StageRevisionHistoryAsync(
            type,
            revision,
            "opening-type.draft-saved",
            cancellationToken
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetOpeningTypeDetailAsync(type, cancellationToken);
    }

    public async Task<OpeningTypeDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var type = await GetRequiredOpeningTypeAsync(slug, cancellationToken);
        type.EnsureVersionMatches(expectedVersion);
        var revision = await GetCurrentDraftAsync(type, cancellationToken);
        var resolved = await ResolveRevisionAsync(revision, cancellationToken);
        type.Publish(revision, resolved.Criteria.ToArray(), clock.GetUtcNow());
        await StageRevisionHistoryAsync(
            type,
            revision,
            "opening-type.published",
            cancellationToken
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetOpeningTypeDetailAsync(type, cancellationToken);
    }

    public async Task<OpeningTypeDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var type = await GetRequiredOpeningTypeAsync(slug, cancellationToken);
        type.EnsureVersionMatches(expectedVersion);
        var published =
            await db
                .OpeningTypeRevisions.Include(x => x.Criteria)
                .SingleOrDefaultAsync(
                    x => x.OpeningTypeId == type.Id && x.Number == type.PublishedNumber,
                    cancellationToken
                )
            ?? throw new HiringConflictException();
        var revision = type.Revise(published);
        await SelectCriterionRevisionsAsync(
            revision,
            published.ToDraft().Criteria.ToArray(),
            cancellationToken
        );
        db.OpeningTypeRevisions.Add(revision);
        await StageRevisionHistoryAsync(
            type,
            revision,
            "opening-type.revision-started",
            cancellationToken
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetOpeningTypeDetailAsync(type, cancellationToken);
    }

    public async Task<PagedResult<OpeningTypeHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningTypesAsync(cancellationToken);
        // Snapshots can contain linked rubric content; preserve that source's read boundary.
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var offset = page.Offset;
        var type = await GetRequiredOpeningTypeAsync(slug, cancellationToken);
        var key = type.Id.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectKey == key && x.SubjectType == "opening-type");
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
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

    private async Task SelectCriterionRevisionsAsync(
        OpeningTypeRevisionRow revision,
        IReadOnlyList<OpeningTypeCriterionReference> references,
        CancellationToken cancellationToken
    )
    {
        if (references.Count > 0 || revision.Criteria.Count > 0)
            await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var slugs = references.Select(x => x.CriterionSlug).ToArray();
        var criteria = await db
            .Criteria.AsNoTracking()
            .Where(x => slugs.Contains(x.Slug))
            .ToArrayAsync(cancellationToken);
        var ids = criteria.Select(x => x.Id).ToArray();
        var numbers = references.Select(x => x.Revision).Distinct().ToArray();
        var revisions = await db
            .Revisions.AsNoTracking()
            .Where(x => ids.Contains(x.CriterionId) && numbers.Contains(x.Number))
            .Select(x => new { x.CriterionId, x.Number })
            .ToArrayAsync(cancellationToken);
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

    private async Task<OpeningTypeRevision> ResolveRevisionAsync(
        OpeningTypeRevisionRow revision,
        CancellationToken cancellationToken
    )
    {
        if (revision.Criteria.Count > 0)
            await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        var ids = revision.Criteria.Select(x => x.CriterionId).ToArray();
        var numbers = revision.Criteria.Select(x => x.CriterionRevision).Distinct().ToArray();
        var rows = await db
            .Revisions.AsNoTracking()
            .Where(x => ids.Contains(x.CriterionId) && numbers.Contains(x.Number))
            .ToArrayAsync(cancellationToken);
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
                    criterion.ToDraft()
                );
            })
            .ToArray();
        return new(revision.Number, revision.ToDraft(), revision.PublishedAt is not null, resolved);
    }

    private async Task<OpeningTypeDetail> GetOpeningTypeDetailAsync(
        OpeningType type,
        CancellationToken cancellationToken
    )
    {
        var revisions = await db
            .OpeningTypeRevisions.AsNoTracking()
            .Include(x => x.Criteria)
            .Where(x => x.OpeningTypeId == type.Id)
            .OrderByDescending(x => x.Number)
            .ToArrayAsync(cancellationToken);
        var draft = revisions.SingleOrDefault(x => x.Number == type.DraftNumber);
        var published = revisions.SingleOrDefault(x => x.Number == type.PublishedNumber);
        return new(
            type.Slug,
            type.Version,
            draft is null ? null : await ResolveRevisionAsync(draft, cancellationToken),
            published is null ? null : await ResolveRevisionAsync(published, cancellationToken),
            revisions
                .Where(x => x.PublishedAt is not null)
                .Select(x => new PublishedOpeningTypeRevision(
                    x.Number,
                    x.Name,
                    x.PublishedAt!.Value
                ))
                .ToArray()
        )
        {
            DraftUpdatedAt = draft is null
                ? null
                : await OpeningTypesQueries.LastChangeTimeAsync(db, type.Id, cancellationToken),
        };
    }

    public async Task<OpeningTypeAuthoringTarget> GetTargetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        var type = await GetRequiredOpeningTypeAsync(slug, cancellationToken);
        var draft = type.DraftNumber is null
            ? null
            : await GetCurrentDraftAsync(type, cancellationToken);
        return new(type, draft);
    }

    public async Task<OpeningTypeDetail> ApplyProposalAsync(
        OpeningTypeAuthoringTarget target,
        OpeningTypeProposal proposal,
        IReadOnlyList<OpeningTypeCriterionReference> references,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningTypesAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Opening type proposal adoption requires the caller's transaction."
            );
        var draft = target.CurrentDraft ?? throw new HiringConflictException();
        target.OpeningType.Save(
            draft,
            new(proposal.Name, proposal.Description, draft.BackgroundNotes, references.ToList())
        );
        await SelectCriterionRevisionsAsync(draft, references, cancellationToken);
        await StageRevisionHistoryAsync(
            target.OpeningType,
            draft,
            "opening-type.proposal-applied",
            cancellationToken,
            conversationId
        );
        await SaveChangesAsync(cancellationToken);
        return await GetOpeningTypeDetailAsync(target.OpeningType, cancellationToken);
    }

    private async Task<OpeningType> GetRequiredOpeningTypeAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.OpeningTypes.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new OpeningTypeNotFoundException();

    private async Task<OpeningTypeRevisionRow> GetCurrentDraftAsync(
        OpeningType type,
        CancellationToken cancellationToken
    ) =>
        await db
            .OpeningTypeRevisions.Include(x => x.Criteria)
            .SingleOrDefaultAsync(
                x => x.OpeningTypeId == type.Id && x.Number == type.DraftNumber,
                cancellationToken
            )
        ?? throw new HiringConflictException();

    private async Task StageRevisionHistoryAsync(
        OpeningType type,
        OpeningTypeRevisionRow revision,
        string action,
        CancellationToken cancellationToken,
        Guid? proposalSource = null
    )
    {
        var now = clock.GetUtcNow();
        var snapshot = await ResolveRevisionAsync(revision, cancellationToken);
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
                JsonSerializer.SerializeToElement(
                    new
                    {
                        type.Version,
                        Revision = snapshot,
                        ProposalSource = proposalSource,
                    }
                ),
                tenantKey: type.OrganizationId.ToString("D")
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
