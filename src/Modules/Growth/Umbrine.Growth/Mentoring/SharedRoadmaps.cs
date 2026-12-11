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
        var assignments = await (
            await access.ReaderAssignmentsAsync(reader, cancellationToken)
        ).ToArrayAsync(cancellationToken);
        var visible = await access.ReadableRoadmapsAsync(cancellationToken);
        var assessmentPeople = await (
            from roadmap in visible
            join assessor in db.RoadmapAssessors.AsNoTracking()
                on roadmap.Id equals assessor.RoadmapId
            where assessor.UserId == reader.UserId && assessor.PersonId == reader.Id
            select roadmap.PersonId
        )
            .Distinct()
            .ToArrayAsync(cancellationToken);
        var ids = assignments.Select(x => x.PersonId).Concat(assessmentPeople).Distinct().ToArray();
        var matches = (await people.ListAsync(cancellationToken))
            .Where(x => ids.Contains(x.Id) && MentoringAssignments.Matches(x.DisplayName, needle))
            .OrderBy(x => x.DisplayName, StringComparer.Ordinal)
            .ThenBy(x => x.Id)
            .ToArray();
        var window = matches.Skip(offset).Take(page.PageSize).ToArray();
        var windowIds = window.Select(x => x.Id).ToArray();
        var started = await visible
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
                    assessmentPeople.Contains(person.Id),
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
        var roadmap = await (await access.ReadableRoadmapsAsync(cancellationToken))
            .Where(x => x.PersonId == subject.Id)
            .OrderBy(x => x.State)
            .ThenByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var set = await VisibleParticipantsAsync(subject, cancellationToken);
        return new(subject.Slug, subject.DisplayName, roadmap?.ToDetail(), set);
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

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string personSlug,
        Guid? roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await audit.SummariesAsync("roadmap", roadmap.Id, page, cancellationToken);
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        string personSlug,
        Guid? roadmapId,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await audit.EntryAsync("roadmap", roadmap.Id, entryId, cancellationToken);
    }

    public async Task<PagedResult<GrowthHistorySummary>> ObjectiveHistoryAsync(
        string personSlug,
        string objectiveSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(personSlug, objectiveSlug, cancellationToken);
        return await audit.SummariesAsync(
            "roadmap-objective",
            objective.Id,
            page,
            cancellationToken
        );
    }

    public async Task<GrowthHistoryEntry> ObjectiveHistoryEntryAsync(
        string personSlug,
        string objectiveSlug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(personSlug, objectiveSlug, cancellationToken);
        return await audit.EntryAsync(
            "roadmap-objective",
            objective.Id,
            entryId,
            cancellationToken
        );
    }

    private async Task<Roadmap> RequireRoadmapAsync(
        string personSlug,
        Guid? roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        return await (await access.ReadableRoadmapsAsync(cancellationToken)).SingleOrDefaultAsync(
            x =>
                x.PersonId == person.Id
                && (roadmapId.HasValue ? x.Id == roadmapId.Value : x.State == RoadmapState.Active),
            cancellationToken
        ) ?? throw new GrowthNotFoundException();
    }

    private async Task<RoadmapObjective> RequireObjectiveAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    )
    {
        var visible = await access.ReadableRoadmapsAsync(cancellationToken);
        var person = await access.FindPersonAsync(personSlug, cancellationToken);
        return await (
            from objective in db.RoadmapObjectives.AsNoTracking()
            join roadmap in visible on objective.RoadmapId equals roadmap.Id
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
        var offset = page.Offset;
        var query = (await access.ReadableRoadmapsAsync(cancellationToken)).Where(x =>
            x.PersonId == person.Id
        );
        var count = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new RoadmapSummary(x.Id, x.Title, x.State, x.CreatedAt, x.ClosedAt))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<SharedRoadmapWorkspace> GetRoadmapAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        var roadmap = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        var set = await VisibleParticipantsAsync(person, cancellationToken);
        return new(person.Slug, person.DisplayName, roadmap.ToDetail(), set);
    }

    // The mentor/reader roster is person-wide, so only a current person-wide relationship reveals it.
    // A plan-only assessor sees that plan's participants through IRoadmapAssessorReadership instead.
    private async Task<IReadOnlyList<RoadmapParticipant>> VisibleParticipantsAsync(
        PersonnelDirectoryEntry subject,
        CancellationToken cancellationToken
    )
    {
        var reader = await access.RequireReaderAsync(cancellationToken);
        var personWide = await access.ReaderAssignmentsAsync(reader, cancellationToken);
        if (!await personWide.AnyAsync(x => x.PersonId == subject.Id, cancellationToken))
            return [];

        return (await participants.GetAsync(subject, cancellationToken)).Participants;
    }
}
