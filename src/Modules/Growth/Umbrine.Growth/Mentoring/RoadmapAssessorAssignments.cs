using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

internal sealed class RoadmapAssessorAssignments(
    GrowthDbContext db,
    MentoringAccess access,
    RoadmapAssessorDirectory directory,
    IPersonnelDirectory people,
    IBusinessResponsibilityReadiness readiness,
    GrowthAudit audit
) : IRoadmapAssessors
{
    public async Task<PagedResult<RoadmapAssessorSummary>> ListAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        var person = await access.FindPersonAsync(personSlug, cancellationToken);
        var offset = page.Offset;
        var query = db.Roadmaps.AsNoTracking().Where(x => x.PersonId == person.Id);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new RoadmapAssessorSummary(
                x.Id,
                x.State,
                x.CreatedAt,
                x.ClosedAt,
                db.RoadmapAssessors.Count(a => a.RoadmapId == x.Id),
                db.ObjectiveReviews.Count(review =>
                    db.RoadmapObjectives.Any(objective =>
                        objective.Id == review.ObjectiveId
                        && objective.RoadmapId == x.Id
                        && (
                            objective.PendingCancellationId != null
                            || review.Status == ObjectiveReviewStatus.AgreementPending
                            || review.Status == ObjectiveReviewStatus.ClaimPending
                        )
                    )
                )
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, count);
    }

    public async Task<RoadmapAssessorSet> GetAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await directory.GetAsync(roadmapId, cancellationToken);
    }

    public async Task<RoadmapAssessorSet> ChangeAsync(
        string personSlug,
        Guid roadmapId,
        ChangeRoadmapAssessor request,
        CancellationToken cancellationToken
    )
    {
        var source = await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var roadmap = await RoadmapWriteLock.AcquireAsync(db, source.Id, cancellationToken);
        roadmap.RequireActive();
        await access.RequireCoordinatorAsync(cancellationToken);
        foreach (
            var row in db.RoadmapAssessors.Local.Where(x => x.RoadmapId == roadmapId).ToArray()
        )
            db.Entry(row).State = EntityState.Detached;
        var tracked = db.RoadmapAssessorSets.Local.SingleOrDefault(x => x.RoadmapId == roadmapId);
        if (tracked is not null)
            db.Entry(tracked).State = EntityState.Detached;
        var set = await db.RoadmapAssessorSets.SingleOrDefaultAsync(
            x => x.RoadmapId == roadmapId,
            cancellationToken
        );
        if ((set?.Version ?? 0) != request.ExpectedVersion)
            throw new GrowthConflictException();
        var isNew = set is null;
        set ??= new() { OrganizationId = db.RequiredOrganization, RoadmapId = roadmapId };
        var existing = set.Assessors.SingleOrDefault(x => x.UserId == request.UserId);
        if (request.IsAssigned)
        {
            var candidate = await people.FindByUserAsync(request.UserId, cancellationToken);
            if (candidate is null || candidate.Id == roadmap.PersonId)
                throw new GrowthValidationException("growth.review.assessor-unavailable");
            if (
                !await readiness.IsReadyAsync(
                    request.UserId,
                    GrowthPermissions.ApproveAssignedObjectives,
                    cancellationToken
                )
            )
                throw new GrowthValidationException("growth.review.assessor-not-ready");
            if (existing is not null)
            {
                if (existing.PersonId != candidate.Id)
                    throw new GrowthValidationException("growth.mentoring.reassign-required");
                return await directory.ProjectAsync(
                    roadmapId,
                    roadmap.State,
                    set,
                    cancellationToken
                );
            }

            set.Assessors.Add(
                new()
                {
                    OrganizationId = db.RequiredOrganization,
                    RoadmapId = roadmapId,
                    UserId = request.UserId,
                    PersonId = candidate.Id,
                    DisplayName = candidate.DisplayName,
                }
            );
        }
        else
        {
            if (existing is null)
                return await directory.ProjectAsync(
                    roadmapId,
                    roadmap.State,
                    set,
                    cancellationToken
                );
            set.Assessors.Remove(existing);
        }

        set.Version++;
        if (isNew)
            db.RoadmapAssessorSets.Add(set);
        var result = await directory.ProjectAsync(roadmapId, roadmap.State, set, cancellationToken);
        audit.Stage(
            "roadmap-assessors",
            roadmapId,
            set.Version,
            request.IsAssigned ? "roadmap-assessor.added" : "roadmap-assessor.removed",
            result
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }

        return result;
    }

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string personSlug,
        Guid roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await audit.SummariesAsync("roadmap-assessors", roadmapId, page, cancellationToken);
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        string personSlug,
        Guid roadmapId,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await audit.EntryAsync("roadmap-assessors", roadmapId, entryId, cancellationToken);
    }

    private async Task<Roadmap> RequireRoadmapAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        var person = await access.FindPersonAsync(personSlug, cancellationToken);
        return await db
            .Roadmaps.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == roadmapId && x.PersonId == person.Id,
                cancellationToken
            )
            ?? throw new GrowthNotFoundException();
    }
}
