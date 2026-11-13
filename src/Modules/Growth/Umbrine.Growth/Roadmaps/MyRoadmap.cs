using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Roadmaps;

internal sealed partial class MyRoadmap(
    GrowthDbContext db,
    RoadmapAuthorization authorization,
    RoadmapFramework framework,
    GrowthAudit audit,
    TimeProvider clock
) : IMyRoadmap
{
    public async Task<MyRoadmapWorkspace> GetAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        var roadmap = await db
            .Roadmaps.AsNoTracking()
            .SingleOrDefaultAsync(x => x.PersonId == person.Id, cancellationToken);
        return new(person.Slug, person.DisplayName, roadmap?.ToDetail());
    }

    public async Task<RoadmapDetail> CreateAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.Roadmaps.AnyAsync(x => x.PersonId == person.Id, cancellationToken))
            throw new GrowthConflictException();
        var roadmap = Roadmap.Create(db.RequiredOrganization, person.Id, clock.GetUtcNow());
        db.Roadmaps.Add(roadmap);
        audit.Stage("roadmap", roadmap.Id, roadmap.Version, "roadmap.created", roadmap.ToDetail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return roadmap.ToDetail();
    }

    public async Task<RoadmapDetail> SaveAsync(
        SaveRoadmapPlan request,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(cancellationToken);
        if (roadmap.Version != request.ExpectedVersion)
            throw new GrowthConflictException();
        RoadmapRules.ValidatePlan(
            request.Content,
            DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)
        );
        if (request.Content.TargetProfile is { } target)
            await framework.RequireProfileAsync(target.Slug, target.Revision, cancellationToken);
        await framework.ValidateRequirementsAsync(
            request.Content.Baselines.Select(x => new ObjectiveRequirement(
                x.SkillSlug,
                x.Revision,
                x.LevelKey,
                null
            )),
            cancellationToken
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        roadmap.Save(request.Content, request.ExpectedVersion);
        audit.Stage(
            "roadmap",
            roadmap.Id,
            roadmap.Version,
            "roadmap.plan-saved",
            roadmap.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return roadmap.ToDetail();
    }

    public async Task<PagedResult<RoadmapObjectiveSummary>> ObjectivesAsync(
        PageRequest page,
        string? skillSlug,
        RoadmapObjectiveState? state,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(cancellationToken);
        var offset = page.Offset;
        if (state.HasValue && !Enum.IsDefined(state.Value))
            throw new GrowthValidationException("collection.state.invalid");
        if (skillSlug?.Length > 100)
            throw new GrowthValidationException("growth.roadmap.reference-invalid");
        var query = db.RoadmapObjectives.AsNoTracking().Where(x => x.RoadmapId == roadmap.Id);
        if (!string.IsNullOrEmpty(skillSlug))
            query = query.Where(x => x.Content.Requirements.Any(r => r.SkillSlug == skillSlug));
        if (state.HasValue)
            query = query.Where(x => x.State == state.Value);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Content.DueOn)
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new RoadmapObjectiveSummary(
                x.Slug,
                x.Version,
                x.Content.Title,
                x.State,
                x.Content.DueOn
            ))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, total);
    }

    public async Task<RoadmapObjectiveDetail> GetObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    ) => (await RequireObjectiveAsync(slug, cancellationToken)).ToDetail();

    public async Task<PagedResult<GrowthHistoryEntry>> HistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(cancellationToken);
        return await audit.HistoryAsync("roadmap", roadmap.Id, page, cancellationToken);
    }

    public async Task<PagedResult<GrowthHistoryEntry>> ObjectiveHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await audit.HistoryAsync("roadmap-objective", objective.Id, page, cancellationToken);
    }

    private async Task<Roadmap> RequireRoadmapAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        return await db.Roadmaps.SingleOrDefaultAsync(
                x => x.PersonId == person.Id,
                cancellationToken
            ) ?? throw new GrowthNotFoundException();
    }

    private async Task<RoadmapObjective> RequireObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(cancellationToken);
        return await db.RoadmapObjectives.SingleOrDefaultAsync(
                x => x.RoadmapId == roadmap.Id && x.Slug == slug,
                cancellationToken
            ) ?? throw new GrowthNotFoundException();
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new GrowthConflictException();
        }
    }
}
