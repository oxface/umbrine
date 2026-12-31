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
    TimeProvider clock,
    RoadmapStartingLevels startingLevels
) : IMyRoadmap
{
    public async Task<MyRoadmapWorkspace> GetAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        var roadmap = await db
            .Roadmaps.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.PersonId == person.Id && x.State == RoadmapState.Active,
                cancellationToken
            );
        return new(person.Slug, person.DisplayName, roadmap?.ToDetail());
    }

    public async Task<RoadmapDetail> CreateAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (
            await db.Roadmaps.AnyAsync(
                x => x.PersonId == person.Id && x.State == RoadmapState.Active,
                cancellationToken
            )
        )
            throw new GrowthConflictException();
        var roadmap = Roadmap.Create(
            db.RequiredOrganization,
            person.Id,
            clock.GetUtcNow(),
            await startingLevels.ListAsync(person.Id, cancellationToken)
        );
        db.Roadmaps.Add(roadmap);
        audit.Stage("roadmap", roadmap.Id, roadmap.Version, "roadmap.created", roadmap.ToDetail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return roadmap.ToDetail();
    }

    public async Task<RoadmapDetail> SaveAsync(
        Guid roadmapId,
        SaveRoadmapPlan request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SaveCoreAsync(roadmapId, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>Writes and flushes the authorized plan in the caller's transaction; never commits it.</summary>
    internal async Task<RoadmapDetail> SaveCoreAsync(
        Guid roadmapId,
        SaveRoadmapPlan request,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        var roadmap = await RoadmapWriteLock.AcquireAsync(db, roadmapId, cancellationToken);
        await RequireRoadmapAsync(roadmapId, cancellationToken);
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
        await startingLevels.ValidateSourcesAsync(
            roadmap.PersonId,
            request.Content.Baselines,
            roadmap.Content.Baselines,
            cancellationToken
        );
        roadmap.Save(request);
        audit.Stage(
            "roadmap",
            roadmap.Id,
            roadmap.Version,
            "roadmap.plan-saved",
            roadmap.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        return roadmap.ToDetail();
    }

    public async Task<PagedResult<RoadmapObjectiveSummary>> ObjectivesAsync(
        Guid? roadmapId,
        PageRequest page,
        string? skillSlug,
        RoadmapObjectiveState? state,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(roadmapId, cancellationToken);
        return await RoadmapQueries.ObjectivesAsync(
            db,
            roadmap.Id,
            page,
            skillSlug,
            state,
            cancellationToken
        );
    }

    public async Task<RoadmapObjectiveDetail> GetObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    ) => (await RequireObjectiveAsync(slug, cancellationToken)).ToDetail();

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        Guid? roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(roadmapId, cancellationToken);
        return await audit.SummariesAsync("roadmap", roadmap.Id, page, cancellationToken);
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        Guid? roadmapId,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(roadmapId, cancellationToken);
        return await audit.EntryAsync("roadmap", roadmap.Id, entryId, cancellationToken);
    }

    public async Task<PagedResult<GrowthHistorySummary>> ObjectiveHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await audit.SummariesAsync(
            "roadmap-objective",
            objective.Id,
            page,
            cancellationToken
        );
    }

    public async Task<GrowthHistoryEntry> ObjectiveHistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await audit.EntryAsync(
            "roadmap-objective",
            objective.Id,
            entryId,
            cancellationToken
        );
    }

    private async Task<Roadmap> RequireRoadmapAsync(
        Guid? roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        return await db.Roadmaps.SingleOrDefaultAsync(
            x =>
                x.PersonId == person.Id
                && (roadmapId.HasValue ? x.Id == roadmapId.Value : x.State == RoadmapState.Active),
            cancellationToken
        ) ?? throw new GrowthNotFoundException();
    }

    private async Task<RoadmapObjective> RequireObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        return await (
            from objective in db.RoadmapObjectives
            join roadmap in db.Roadmaps on objective.RoadmapId equals roadmap.Id
            where roadmap.PersonId == person.Id && objective.Slug == slug
            select objective
        ).SingleOrDefaultAsync(cancellationToken) ?? throw new GrowthNotFoundException();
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
