using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

internal sealed partial class SharedRoadmaps(
    GrowthDbContext db,
    MentoringAccess access,
    ParticipantDirectory participants,
    IPersonnelDirectory people,
    GrowthAudit audit,
    RoadmapFramework framework
) : ISharedRoadmaps
{
    public async Task<PagedResult<SharedRoadmapSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        var reader = await access.RequireReaderAsync(cancellationToken);
        var offset = page.Offset;
        var needle = MentoringAssignments.Search(search);
        var assignments = await access.Assignments(reader).ToArrayAsync(cancellationToken);
        var ids = assignments.Select(x => x.PersonId).Distinct().ToArray();
        var matches = (await people.ListAsync(cancellationToken))
            .Where(x => ids.Contains(x.Id) && MentoringAssignments.Matches(x.DisplayName, needle))
            .OrderBy(x => x.DisplayName, StringComparer.Ordinal)
            .ThenBy(x => x.Id)
            .ToArray();
        var window = matches.Skip(offset).Take(page.PageSize).ToArray();
        var windowIds = window.Select(x => x.Id).ToArray();
        var started = await db
            .Roadmaps.AsNoTracking()
            .Where(x => windowIds.Contains(x.PersonId) && x.State == RoadmapState.Active)
            .Select(x => x.PersonId)
            .ToArrayAsync(cancellationToken);
        return new(
            window
                .Select(person => new SharedRoadmapSummary(
                    person.Slug,
                    person.DisplayName,
                    assignments
                        .Where(x => x.PersonId == person.Id)
                        .Select(x => x.Kind)
                        .Order()
                        .ToArray(),
                    started.Contains(person.Id)
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            matches.Length
        );
    }

    public async Task<SharedRoadmapWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var subject = await access.RequireAssignedAsync(personSlug, cancellationToken);
        var roadmap = await db
            .Roadmaps.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.PersonId == subject.Id && x.State == RoadmapState.Active,
                cancellationToken
            );
        var set = await participants.GetAsync(subject, cancellationToken);
        return new(subject.Slug, subject.DisplayName, roadmap?.ToDetail(), set.Participants);
    }

    public async Task<PagedResult<RoadmapObjectiveSummary>> ObjectivesAsync(
        string personSlug,
        Guid? roadmapId,
        PageRequest page,
        string? skillSlug,
        RoadmapObjectiveState? state,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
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
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    ) => (await RequireObjectiveAsync(personSlug, objectiveSlug, cancellationToken)).ToDetail();

    public async Task<PagedResult<GrowthHistoryEntry>> HistoryAsync(
        string personSlug,
        Guid? roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await audit.HistoryAsync("roadmap", roadmap.Id, page, cancellationToken);
    }

    public async Task<PagedResult<GrowthHistoryEntry>> ObjectiveHistoryAsync(
        string personSlug,
        string objectiveSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(personSlug, objectiveSlug, cancellationToken);
        return await audit.HistoryAsync("roadmap-objective", objective.Id, page, cancellationToken);
    }

    private async Task<Roadmap> RequireRoadmapAsync(
        string personSlug,
        Guid? roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        return await db
                .Roadmaps.AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.PersonId == person.Id
                        && (
                            roadmapId.HasValue
                                ? x.Id == roadmapId.Value
                                : x.State == RoadmapState.Active
                        ),
                    cancellationToken
                )
            ?? throw new GrowthNotFoundException();
    }

    private async Task<RoadmapObjective> RequireObjectiveAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        return await (
                from objective in db.RoadmapObjectives.AsNoTracking()
                join roadmap in db.Roadmaps.AsNoTracking() on objective.RoadmapId equals roadmap.Id
                where roadmap.PersonId == person.Id && objective.Slug == objectiveSlug
                select objective
            ).SingleOrDefaultAsync(cancellationToken) ?? throw new GrowthNotFoundException();
    }

    public async Task<PagedResult<RoadmapSummary>> RoadmapsAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        return await RoadmapQueries.ListAsync(db, person.Id, page, cancellationToken);
    }

    public async Task<SharedRoadmapWorkspace> GetRoadmapAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        var roadmap = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        var set = await participants.GetAsync(person, cancellationToken);
        return new(person.Slug, person.DisplayName, roadmap.ToDetail(), set.Participants);
    }
}
