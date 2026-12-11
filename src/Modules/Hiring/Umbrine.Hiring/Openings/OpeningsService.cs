using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Interviewers;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings;

internal sealed class OpeningsService(
    HiringDbContext db,
    OpeningAuthorization authorization,
    OpeningSources sources,
    CriterionAuthorization criterionAuthorization,
    OpeningTypeAuthorization typeAuthorization,
    InterviewerAuthorization interviewerAuthorization,
    IActorContextAccessor actors,
    TimeProvider clock
) : IOpeningsService, IOpeningAuthoring
{
    public async Task<PagedResult<OpeningSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningsAsync(cancellationToken);
        var offset = page.Offset;
        if (sort is not (null or "" or "name" or "code"))
            throw new HiringValidationException("collection.sort.invalid");
        var query = OpeningsFilters.Apply(OpeningsQueries.Current(db), search);
        var count = await query.CountAsync(cancellationToken);
        var ordered = (sort, descending) switch
        {
            ("code", true) => query.OrderByDescending(x => x.Code),
            ("code", false) => query.OrderBy(x => x.Code),
            (_, true) => query.OrderByDescending(x => x.Name),
            _ => query.OrderBy(x => x.Name),
        };
        var items = await ordered
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new OpeningSummary(x.CodeSlug ?? x.Slug, x.Name) { Code = x.Code })
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<OpeningDetail> CreateAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = Opening.Create(db.RequiredOrganization, clock.GetUtcNow());
        db.Openings.Add(opening);
        var detail = await GetDetailAsync(opening, cancellationToken);
        StageHistory(opening, detail, "opening.created");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<OpeningDetail> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewOpeningsAsync(cancellationToken);
        return await GetDetailAsync(
            await OpeningsQueries
                .ForSlug(db, slug)
                .AsNoTracking()
                .AsSplitQuery()
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new OpeningNotFoundException(),
            cancellationToken
        );
    }

    public async Task<OpeningDetail> SaveDraftAsync(
        string slug,
        SaveOpeningDraft request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        Opening.Validate(request.Content);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = await GetRequiredOpeningAsync(slug, cancellationToken);
        opening.EnsureVersionMatches(request.ExpectedVersion);
        await sources.LockAsync([opening.ToDraft(), request.Content], cancellationToken);
        var previous = await GetDetailAsync(opening, cancellationToken);
        if (previous.SourceVersion != request.ExpectedSourceVersion)
            throw new HiringConflictException();
        // Resolve before adopting, so invalid or unauthorized references never enter the saved draft.
        var source = await sources.ResolveAsync(request.Content, cancellationToken);
        var alias = OpeningCode.ToAlias(request.Content.Code);
        if (
            alias is not null
            && await db.OpeningAddresses.AnyAsync(
                x => x.Slug == alias && x.OpeningId != opening.Id,
                cancellationToken
            )
        )
            throw new HiringValidationException("hiring.opening.code-in-use");

        opening.Save(request.Content, source);
        var detail = ToDetail(opening, source);
        StageHistory(opening, detail, "opening.draft-saved");
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<PagedResult<OpeningHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningsAsync(cancellationToken);
        await criterionAuthorization.EnsureCanViewCriteriaAsync(cancellationToken);
        await typeAuthorization.EnsureCanViewOpeningTypesAsync(cancellationToken);
        var offset = page.Offset;
        var opening = await GetRequiredOpeningAsync(slug, cancellationToken);
        var key = opening.Id.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == "opening" && x.SubjectKey == key);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);

        // Pool snapshots follow the live pool read's audience, not the broader Opening-history one.
        var withholdsPool = !await interviewerAuthorization.CanViewAsync(cancellationToken);
        return new(
            rows.Select(x => new OpeningHistoryEntry(
                    x.Id,
                    x.OccurredAt,
                    x.ActorKey!,
                    x.Action,
                    x.SchemaVersion,
                    withholdsPool && x.Action == InterviewerAuthorization.PoolHistoryAction
                        ? null
                        : x.Details
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }

    public async Task<OpeningAuthoringTarget> GetTargetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        var opening = await GetRequiredOpeningAsync(slug, cancellationToken);
        return new(opening, await GetDetailAsync(opening, cancellationToken));
    }

    public async Task<OpeningDetail> ApplyProposalAsync(
        OpeningAuthoringTarget target,
        OpeningDraft content,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Opening adoption requires a transaction.");
        // The adopted draft's effective rubric, under the caller's source locks, decides its targets.
        var source = await sources.ResolveAsync(content, cancellationToken);
        target.Opening.Save(content with { Code = target.Opening.Code }, source);
        var detail = await GetDetailAsync(target.Opening, cancellationToken);
        StageHistory(target.Opening, detail, "opening.proposal-applied", conversationId);
        await SaveChangesAsync(cancellationToken);
        return detail;
    }

    private async Task<Opening> GetRequiredOpeningAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await OpeningsQueries
            .ForSlug(db, slug)
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new OpeningNotFoundException();

    private async Task<OpeningDetail> GetDetailAsync(
        Opening opening,
        CancellationToken cancellationToken
    )
    {
        var source = await sources.ResolveAsync(opening.ToDraft(), cancellationToken);
        return ToDetail(opening, source);
    }

    private static OpeningDetail ToDetail(Opening opening, OpeningSource source) =>
        new(
            opening.UrlSlug,
            opening.Version,
            opening.ToDraft(),
            OpeningSources.Version(source),
            source
        );

    private void StageHistory(
        Opening opening,
        OpeningDetail detail,
        string action,
        Guid? conversationId = null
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
                "opening",
                opening.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new { Opening = detail, ProposalSource = conversationId }
                ),
                tenantKey: opening.OrganizationId.ToString("D")
            )
        );
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.GetBaseException()
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_opening_addresses"
                    }
            )
        {
            throw new HiringValidationException("hiring.opening.code-in-use");
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
    }
}
