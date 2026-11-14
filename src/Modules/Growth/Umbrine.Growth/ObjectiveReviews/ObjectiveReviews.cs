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
    RoadmapAuthorization owners,
    MentoringAccess mentoring,
    IPersonnelDirectory people,
    IBusinessPermissions permissions,
    IBusinessResponsibilityReadiness readiness,
    IActorContextAccessor actors,
    GrowthAudit audit,
    TimeProvider clock
)
    : IMyObjectiveReviews,
        IAssignedObjectiveReviews,
        ISharedObjectiveReviews,
        IObjectiveApprovers,
        IMyObjectiveReviewWork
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
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var userId))
            throw new AccessDeniedException();
        return await people.FindByUserAsync(userId, cancellationToken)
            ?? throw new AccessDeniedException();
    }

    private async Task<RoadmapObjective> AssignedObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var person = await ReviewerAsync(cancellationToken);
        return await (
                from objective in db.RoadmapObjectives.AsNoTracking()
                join review in db.ObjectiveReviews on objective.Id equals review.ObjectiveId
                where
                    objective.Slug == slug
                    && review.ApproverUserId == person.UserId
                    && review.ApproverPersonId == person.Id
                select objective
            ).SingleOrDefaultAsync(cancellationToken) ?? throw new GrowthNotFoundException();
    }

    private async Task<ObjectiveReviewActor> ActorAsync(CancellationToken cancellationToken)
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var userId))
            throw new AccessDeniedException();
        var person =
            await people.FindByUserAsync(userId, cancellationToken)
            ?? throw new AccessDeniedException();
        return new(userId, person.Id, person.DisplayName);
    }

    private async Task<ObjectiveApprover?> ApproverAsync(
        ObjectiveReview? review,
        CancellationToken cancellationToken
    )
    {
        if (review?.ApproverUserId is not { } userId || review.ApproverPersonId is not { } personId)
            return null;
        var current = await people.FindByUserAsync(userId, cancellationToken);
        var ready =
            current?.Id == personId
            && await readiness.IsReadyAsync(
                userId,
                GrowthPermissions.ApproveAssignedObjectives,
                cancellationToken
            );
        return new(new(userId, personId, review.ApproverName), ready);
    }

    private async Task RequireReadyAsync(
        ObjectiveReview review,
        CancellationToken cancellationToken
    )
    {
        if ((await ApproverAsync(review, cancellationToken))?.IsReady != true)
            throw new GrowthValidationException("growth.review.approver-not-ready");
    }

    private async Task<ObjectiveReviewDetail> DetailAsync(
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        var review = await db
            .ObjectiveReviews.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken);
        var draft = await db
            .ObjectiveClaimDrafts.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken);
        var records = await RecordsAsync(objective.Id, cancellationToken);
        return new(
            objective.Slug,
            review?.Version ?? 0,
            review?.AssignmentVersion ?? 0,
            await ApproverAsync(review, cancellationToken),
            review?.Status ?? ObjectiveReviewStatus.Draft,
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
                )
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
        var person = await mentoring.RequireAssignedAsync(personSlug, cancellationToken);
        return await DetailAsync(
            await PersonObjectiveAsync(person.Id, objectiveSlug, cancellationToken),
            cancellationToken
        );
    }
}
