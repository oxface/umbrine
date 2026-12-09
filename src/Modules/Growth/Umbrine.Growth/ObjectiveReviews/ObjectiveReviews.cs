using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews(
    GrowthDbContext db,
    RoadmapFramework framework,
    RoadmapAssessorDirectory assessors,
    RoadmapAuthorization owners,
    MentoringAccess mentoring,
    IPersonnelDirectory people,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    GrowthAudit audit,
    TimeProvider clock
) : IMyObjectiveReviews, IAssignedObjectiveReviews, ISharedObjectiveReviews, IMyObjectiveReviewWork
{
    private async Task<RoadmapObjective> OwnObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var person = await owners.RequireSelfAsync(cancellationToken);
        return await PersonObjectiveAsync(person.Id, slug, cancellationToken);
    }

    private async Task<RoadmapObjective> PersonObjectiveAsync(
        Guid personId,
        string slug,
        CancellationToken cancellationToken
    ) =>
        await (
            from objective in db.RoadmapObjectives
            join roadmap in db.Roadmaps on objective.RoadmapId equals roadmap.Id
            where roadmap.PersonId == personId && objective.Slug == slug
            select objective
        ).SingleOrDefaultAsync(cancellationToken) ?? throw new GrowthNotFoundException();

    private async Task RequireOwnerAsync(
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        var person = await owners.RequireSelfAsync(cancellationToken);
        if (
            !await db
                .Roadmaps.AsNoTracking()
                .AnyAsync(
                    x => x.Id == objective.RoadmapId && x.PersonId == person.Id,
                    cancellationToken
                )
        )
            throw new GrowthNotFoundException();
    }

    private async Task<PersonnelDirectoryEntry> ReviewerAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                GrowthPermissions.ApproveAssignedObjectives,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        return await FindLinkedActorAsync(cancellationToken) ?? throw new AccessDeniedException();
    }

    private Task<PersonnelDirectoryEntry?> FindLinkedActorAsync(CancellationToken cancellationToken)
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var userId))
            throw new AccessDeniedException();
        return people.FindByUserAsync(userId, cancellationToken);
    }

    private IQueryable<Roadmap> AssignedRoadmaps(Guid userId, Guid personId) =>
        db
            .Roadmaps.AsNoTracking()
            .Where(roadmap =>
                roadmap.PersonId != personId
                && db.RoadmapAssessors.Any(assessor =>
                    assessor.RoadmapId == roadmap.Id
                    && assessor.UserId == userId
                    && assessor.PersonId == personId
                )
            );

    private async Task<RoadmapObjective> AssignedObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var person = await ReviewerAsync(cancellationToken);
        var assigned = AssignedRoadmaps(person.UserId!.Value, person.Id);
        return await db
            .RoadmapObjectives.AsNoTracking()
            .SingleOrDefaultAsync(
                objective =>
                    objective.Slug == slug && assigned.Any(x => x.Id == objective.RoadmapId),
                cancellationToken
            )
            ?? throw new GrowthNotFoundException();
    }

    private async Task<ObjectiveReviewActor> ActorAsync(CancellationToken cancellationToken)
    {
        var person = await FindLinkedActorAsync(cancellationToken);
        if (person?.UserId is not { } userId)
            throw new AccessDeniedException();
        return new(userId, person.Id, person.DisplayName);
    }

    private async Task RequireReadyAsync(
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        if (
            !(await assessors.GetAsync(objective.RoadmapId, cancellationToken)).Assessors.Any(x =>
                x.IsReady
            )
        )
            throw new GrowthValidationException("growth.review.assessor-not-ready");
    }

    private async Task<ObjectiveReviewDetail> DetailAsync(
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        var review = await db
            .ObjectiveReviews.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken);
        var records = await RecordsAsync(objective.Id, cancellationToken);
        var assignment = await assessors.GetAsync(objective.RoadmapId, cancellationToken);
        var actor = await ActorAsync(cancellationToken);
        var isOwner = await db.Roadmaps.AnyAsync(
            x => x.Id == objective.RoadmapId && x.PersonId == actor.PersonId,
            cancellationToken
        );

        // An unsent completion draft stays private to the employee until it is submitted.
        var draft = isOwner
            ? await db
                .ObjectiveClaimDrafts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken)
            : null;
        var canDecide =
            assignment.State == RoadmapState.Active
            && assignment.Assessors.Any(x =>
                x.Actor.UserId == actor.UserId && x.Actor.PersonId == actor.PersonId && x.IsReady
            )
            && await permissions.IsAllowedAsync(
                GrowthPermissions.ApproveAssignedObjectives,
                cancellationToken
            )
            && !isOwner;
        return new(
            objective.Slug,
            review?.Version ?? 0,
            assignment.Version,
            assignment.Assessors,
            objective.PendingCancellationId is not null
                ? ObjectiveReviewStatus.CancellationPending
                : review?.Status ?? ObjectiveReviewStatus.Draft,
            review?.AgreedRequestId,
            review?.CurrentSubmissionId,
            draft?.ToDetail() ?? new(0, "", []),
            records
                .Where(x => x.Kind == "agreement-request")
                .Select(x => x.Read<ObjectiveAgreementRequest>())
                .ToArray(),
            records
                .Where(x => x.Kind == "agreement-decision")
                .Select(x => x.Read<ObjectiveAgreementDecision>())
                .ToArray(),
            records
                .Where(x => x.Kind == "claim-submission")
                .Select(x => x.Read<ObjectiveClaimSubmission>())
                .ToArray(),
            records
                .Where(x => x.Kind == "claim-decision")
                .Select(x => x.Read<ObjectiveClaimDecision>())
                .ToArray(),
            await db
                .Roadmaps.AsNoTracking()
                .AnyAsync(
                    x => x.Id == objective.RoadmapId && x.State == RoadmapState.Closed,
                    cancellationToken
                ),
            canDecide,
            assignment.State == RoadmapState.Active
                && review?.HasAgreedWork == true
                && objective.PendingCancellationId is null
                && objective.State
                    is not (RoadmapObjectiveState.Accepted or RoadmapObjectiveState.Cancelled),
            records
                .Where(x => x.Kind == "cancellation-request")
                .Select(x => x.Read<ObjectiveCancellationRequest>())
                .ToArray(),
            records
                .Where(x => x.Kind == "cancellation-decision")
                .Select(x => x.Read<ObjectiveCancellationDecision>())
                .ToArray()
        );
    }

    private Task<ObjectiveReviewRecord[]> RecordsAsync(
        Guid objectiveId,
        CancellationToken cancellationToken
    ) =>
        db
            .ObjectiveReviewRecords.AsNoTracking()
            .Where(x => x.ObjectiveId == objectiveId)
            .OrderBy(x => x.RecordedAt)
            .ThenBy(x => x.Id)
            .ToArrayAsync(cancellationToken);

    private async Task<ObjectiveReviewDetail> ChangeAsync(
        RoadmapObjective objective,
        string action,
        Func<RoadmapObjective, ObjectiveReview?, Task> change,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        objective = await ObjectiveWriteLock.AcquireAsync(db, objective, cancellationToken);
        if (objective.State is RoadmapObjectiveState.Accepted or RoadmapObjectiveState.Cancelled)
            throw new GrowthConflictException();
        var review = await ObjectiveWriteLock.ReviewAsync(db, objective.Id, cancellationToken);
        await change(objective, review);
        review ??= db.ObjectiveReviews.Local.SingleOrDefault(x => x.ObjectiveId == objective.Id);
        audit.Stage(
            "objective-review",
            objective.Id,
            review?.Version ?? 0,
            action,
            new { Review = review, ObjectiveVersion = objective.Version }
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
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new GrowthConflictException();
        }

        return await DetailAsync(objective, cancellationToken);
    }

    private void Record(RoadmapObjective objective, Guid id, string kind, object content) =>
        db.ObjectiveReviewRecords.Add(
            ObjectiveReviewRecord.Create(
                db.RequiredOrganization,
                objective.Id,
                id,
                kind,
                clock.GetUtcNow(),
                content
            )
        );

    private static ObjectiveReview RequireReview(ObjectiveReview? review) =>
        review ?? throw new GrowthConflictException();

    async Task<ObjectiveReviewDetail> IMyObjectiveReviews.GetAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    ) =>
        await DetailAsync(
            await OwnObjectiveAsync(objectiveSlug, cancellationToken),
            cancellationToken
        );

    async Task<ObjectiveReviewDetail> ISharedObjectiveReviews.GetAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    )
    {
        await mentoring.RequireReaderAsync(cancellationToken);
        var person = await mentoring.FindPersonAsync(personSlug, cancellationToken);
        var objective = await PersonObjectiveAsync(person.Id, objectiveSlug, cancellationToken);
        await mentoring.RequireRoadmapAsync(personSlug, objective.RoadmapId, cancellationToken);
        return await DetailAsync(objective, cancellationToken);
    }
}
