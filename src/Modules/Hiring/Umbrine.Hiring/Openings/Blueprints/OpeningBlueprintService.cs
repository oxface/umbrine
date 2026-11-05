using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Blueprints.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Blueprints;

internal sealed class OpeningBlueprintService(
    HiringDbContext db,
    IOpeningsService openings,
    OpeningAuthorization authorization,
    OpeningSources sources,
    IActorContextAccessor actors,
    TimeProvider clock
) : IOpeningBlueprintService, IOpeningBlueprintAuthoring
{
    public async Task<OpeningBlueprintDetail> GetAsync(
        string openingSlug,
        CancellationToken cancellationToken
    ) => ToDetail(await ReadTargetAsync(openingSlug, cancellationToken));

    public async Task<OpeningBlueprintDetail> SaveAsync(
        string openingSlug,
        SaveOpeningBlueprint request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        OpeningBlueprintRules.Validate(request.Content, request.Context);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await OpeningsQueries.LockAsync(db, openingSlug, cancellationToken);
        var target = await GetTargetAsync(openingSlug, cancellationToken);
        await sources.LockAsync([target.Opening.Draft], cancellationToken);
        target = await ReadTargetAsync(openingSlug, cancellationToken);
        if (target.SourceVersion != request.ExpectedSourceVersion)
            throw new HiringConflictException();
        OpeningBlueprintRules.ValidateReferences(request.Content, target.Opening, target.Content);
        var result = await SaveContentAsync(
            target,
            request,
            "opening.blueprint-saved",
            null,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<OpeningBlueprintTarget> GetTargetAsync(
        string openingSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        return await ReadTargetAsync(openingSlug, cancellationToken);
    }

    public async Task<OpeningBlueprintDetail> ApplyProposalAsync(
        OpeningBlueprintTarget target,
        OpeningBlueprintContent proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Blueprint adoption requires a transaction.");
        OpeningBlueprintRules.ValidateReferences(proposal, target.Opening);
        return await SaveContentAsync(
            target,
            new(proposal, target.Context, target.Version, target.SourceVersion),
            "opening.blueprint-proposal-applied",
            conversationId,
            cancellationToken
        );
    }

    private async Task<OpeningBlueprintDetail> SaveContentAsync(
        OpeningBlueprintTarget target,
        SaveOpeningBlueprint request,
        string action,
        Guid? conversationId,
        CancellationToken cancellationToken
    )
    {
        var blueprint =
            target.Blueprint ?? OpeningBlueprint.Create(db.RequiredOrganization, target.OpeningId);
        if (target.Blueprint is null)
            db.OpeningBlueprints.Add(blueprint);
        blueprint.Save(request, target.SourceVersion);
        var result = ToDetail(target with { Blueprint = blueprint });
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                "opening-blueprint",
                target.OpeningId.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new
                    {
                        Blueprint = result.Content,
                        result.Context,
                        result.Version,
                        result.SourceVersion,
                        ProposalSource = conversationId,
                    }
                ),
                tenantKey: db.RequiredOrganizationKey
            )
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }

        return result;
    }

    private async Task<OpeningBlueprintTarget> ReadTargetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var opening = await openings.GetAsync(slug, cancellationToken);
        var id = await db
            .Openings.Where(x => x.Slug == slug)
            .Select(x => x.Id)
            .SingleAsync(cancellationToken);
        return new(
            id,
            opening,
            await OpeningBlueprintQueries.ForOpening(db, id).SingleOrDefaultAsync(cancellationToken)
        );
    }

    private static OpeningBlueprintDetail ToDetail(OpeningBlueprintTarget target) =>
        new(
            target.Opening.Slug,
            target.Version,
            target.Content,
            target.Context,
            target.SourceVersion,
            target.Blueprint is not null && target.Blueprint.SourceVersion != target.SourceVersion,
            OpeningBlueprintRules.Analyze(target.Content, target.Opening),
            target.Opening
        );

    public async Task<PagedResult<OpeningBlueprintHistoryEntry>> GetHistoryAsync(
        string openingSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var target = await ReadTargetAsync(openingSlug, cancellationToken);
        var key = target.OpeningId.ToString("D");
        var offset = page.Offset;
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == "opening-blueprint" && x.SubjectKey == key);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(x => new OpeningBlueprintHistoryEntry(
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
}
