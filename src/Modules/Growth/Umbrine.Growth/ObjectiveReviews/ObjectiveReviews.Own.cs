using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    public async Task<ObjectiveReviewDetail> RequestAgreementAsync(
        string objectiveSlug,
        RequestObjectiveAgreement request,
        CancellationToken cancellationToken
    )
    {
        var source = await OwnObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-agreement.requested",
            async (objective, existing) =>
            {
                await RequireOwnerAsync(objective, cancellationToken);
                objective.RequireNoCancellation();
                var review =
                    existing
                    ?? new ObjectiveReview
                    {
                        OrganizationId = db.RequiredOrganization,
                        ObjectiveId = objective.Id,
                        Status = ObjectiveReviewStatus.Draft,
                    };
                review.EnsureVersion(request.ExpectedVersion);
                objective.EnsureVersion(request.ExpectedObjectiveVersion);
                await RequireReadyAsync(objective, cancellationToken);
                if (
                    review.Status
                        is not (
                            ObjectiveReviewStatus.Draft
                            or ObjectiveReviewStatus.AgreementReturned
                        )
                    && !(
                        review.Status == ObjectiveReviewStatus.ClaimReturned
                        && review.AgreedRequestId is null
                    )
                )
                    throw new GrowthConflictException();
                var scope = ObjectiveWriteLock.Scope(objective);
                if (
                    string.IsNullOrWhiteSpace(scope.Title)
                    || string.IsNullOrWhiteSpace(scope.Activities)
                    || string.IsNullOrWhiteSpace(scope.EvidenceExpectations)
                )
                    throw new GrowthValidationException("growth.review.agreement-incomplete");
                if (existing is null)
                    db.ObjectiveReviews.Add(review);
                var id = Guid.CreateVersion7(clock.GetUtcNow());
                Record(
                    objective,
                    id,
                    "agreement-request",
                    new ObjectiveAgreementRequest(
                        id,
                        scope,
                        await ActorAsync(cancellationToken),
                        clock.GetUtcNow()
                    )
                );
                review.AgreementRequestId = id;
                review.Status = ObjectiveReviewStatus.AgreementPending;
                review.Version++;
            },
            cancellationToken
        );
    }

    public async Task<ObjectiveReviewDetail> SaveClaimDraftAsync(
        string objectiveSlug,
        SaveObjectiveClaimDraft request,
        CancellationToken cancellationToken
    )
    {
        var source = await OwnObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-claim.draft-saved",
            async (objective, _) =>
            {
                await RequireOwnerAsync(objective, cancellationToken);
                if (
                    request.Description.Length > 16000
                    || request.ProgressKeys is null
                    || request.ProgressKeys.Count > 200
                    || request.ProgressKeys.Distinct(StringComparer.Ordinal).Count()
                        != request.ProgressKeys.Count
                    || request.ProgressKeys.Any(x =>
                        !objective.Content.Progress.Any(p => p.Key == x)
                    )
                )
                    throw new GrowthValidationException("growth.review.claim-invalid");
                var draft = await db.ObjectiveClaimDrafts.SingleOrDefaultAsync(
                    x => x.ObjectiveId == objective.Id,
                    cancellationToken
                );
                if (draft is not null)
                    await db.Entry(draft).ReloadAsync(cancellationToken);
                if ((draft?.Version ?? 0) != request.ExpectedVersion)
                    throw new GrowthConflictException();
                if (draft is null)
                {
                    draft = new()
                    {
                        OrganizationId = db.RequiredOrganization,
                        ObjectiveId = objective.Id,
                    };
                    db.ObjectiveClaimDrafts.Add(draft);
                }

                draft.Version++;
                draft.Description = request.Description;
                draft.ProgressKeys = request.ProgressKeys.ToArray();
                audit.Stage(
                    "objective-claim-draft",
                    objective.Id,
                    draft.Version,
                    "objective-claim-draft.saved",
                    draft.ToDetail()
                );
            },
            cancellationToken
        );
    }

    public async Task<ObjectiveReviewDetail> SubmitClaimAsync(
        string objectiveSlug,
        SubmitObjectiveClaim request,
        CancellationToken cancellationToken
    )
    {
        var source = await OwnObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-claim.submitted",
            async (objective, existing) =>
            {
                await RequireOwnerAsync(objective, cancellationToken);
                objective.RequireNoCancellation();
                var review = RequireReview(existing);
                review.EnsureVersion(request.ExpectedVersion);
                objective.EnsureVersion(request.ExpectedObjectiveVersion);
                await RequireReadyAsync(objective, cancellationToken);
                if (
                    review.AgreedRequestId is not { } agreementId
                    || review.Status
                        is not (
                            ObjectiveReviewStatus.Agreed
                            or ObjectiveReviewStatus.ClaimPending
                            or ObjectiveReviewStatus.ClaimReturned
                        )
                )
                    throw new GrowthConflictException();
                var draft = await db
                    .ObjectiveClaimDrafts.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken);
                if ((draft?.Version ?? 0) != request.ExpectedDraftVersion)
                    throw new GrowthConflictException();
                if (
                    draft is null
                    || string.IsNullOrWhiteSpace(draft.Description)
                    || draft.ProgressKeys.Any(x => !objective.Content.Progress.Any(p => p.Key == x))
                )
                    throw new GrowthValidationException("growth.review.claim-incomplete");
                var progress = objective
                    .Content.Progress.Where(x => draft.ProgressKeys.Contains(x.Key))
                    .Select(x => new RoadmapProgressEntry(
                        x.Key,
                        x.RecordedOn,
                        x.Notes,
                        x.Evidence.ToArray()
                    ))
                    .ToArray();
                var id = Guid.CreateVersion7(clock.GetUtcNow());
                Record(
                    objective,
                    id,
                    "claim-submission",
                    new ObjectiveClaimSubmission(
                        id,
                        agreementId,
                        draft.Description,
                        progress,
                        await ActorAsync(cancellationToken),
                        clock.GetUtcNow()
                    )
                );
                review.CurrentSubmissionId = id;
                review.Status = ObjectiveReviewStatus.ClaimPending;
                review.Version++;
            },
            cancellationToken
        );
    }
}
