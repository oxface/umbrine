using Umbrine.Growth.Contracts;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    public async Task<ObjectiveReviewDetail> RequestCancellationAsync(
        string objectiveSlug,
        RequestObjectiveCancellation request,
        CancellationToken cancellationToken
    )
    {
        var source = await OwnObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-cancellation.requested",
            async (objective, existing) =>
            {
                await RequireOwnerAsync(objective, cancellationToken);
                var review = RequireReview(existing);
                review.EnsureVersion(request.ExpectedVersion);
                if (!review.HasAgreedWork)
                    throw new GrowthConflictException();

                var id = Guid.CreateVersion7(clock.GetUtcNow());
                objective.RequestCancellation(id, request.Reason, request.ExpectedObjectiveVersion);
                Record(
                    objective,
                    id,
                    "cancellation-request",
                    new ObjectiveCancellationRequest(
                        id,
                        request.Reason.Trim(),
                        await ActorAsync(cancellationToken),
                        clock.GetUtcNow()
                    )
                );
                review.Version++;
            },
            cancellationToken
        );
    }

    public async Task<ObjectiveReviewDetail> WithdrawCancellationAsync(
        string objectiveSlug,
        WithdrawObjectiveCancellation request,
        CancellationToken cancellationToken
    )
    {
        var source = await OwnObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-cancellation.withdrawn",
            async (objective, existing) =>
            {
                await RequireOwnerAsync(objective, cancellationToken);
                var review = RequireReview(existing);
                review.EnsureVersion(request.ExpectedVersion);
                objective.ResolveCancellation(request.RequestId);
                await RecordCancellationDecisionAsync(
                    objective,
                    request.RequestId,
                    ObjectiveCancellationOutcome.Withdrawn,
                    "",
                    cancellationToken
                );
                review.Version++;
            },
            cancellationToken
        );
    }

    public async Task<ObjectiveReviewDetail> DecideCancellationAsync(
        string objectiveSlug,
        DecideObjectiveCancellation request,
        CancellationToken cancellationToken
    )
    {
        var source = await AssignedObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-cancellation.decided",
            async (objective, existing) =>
            {
                var review = RequireReview(existing);
                await RequireCurrentReviewerAsync(
                    objective,
                    request.ExpectedAssignmentVersion,
                    cancellationToken
                );
                review.EnsureVersion(request.ExpectedVersion);
                if (objective.PendingCancellationId != request.RequestId)
                    throw new GrowthConflictException();

                var explanation = request.Explanation?.Trim() ?? "";
                if (!request.IsConfirmed)
                    ValidateExplanation(explanation);
                else if (explanation.Length > 16000)
                    throw new GrowthValidationException("growth.review.explanation-required");

                if (request.IsConfirmed)
                {
                    var pending = (await RecordsAsync(objective.Id, cancellationToken))
                        .Single(x => x.Id == request.RequestId)
                        .Read<ObjectiveCancellationRequest>();
                    objective.ConfirmCancellation(pending.Id, pending.Reason);
                    review.Status = ObjectiveReviewStatus.Cancelled;
                    audit.Stage(
                        "roadmap-objective",
                        objective.Id,
                        objective.Version,
                        "roadmap-objective.cancelled",
                        objective.ToDetail()
                    );
                }
                else
                {
                    objective.ResolveCancellation(request.RequestId);
                }

                await RecordCancellationDecisionAsync(
                    objective,
                    request.RequestId,
                    request.IsConfirmed
                        ? ObjectiveCancellationOutcome.Confirmed
                        : ObjectiveCancellationOutcome.Declined,
                    explanation,
                    cancellationToken
                );
                review.Version++;
            },
            cancellationToken
        );
    }

    private async Task RecordCancellationDecisionAsync(
        RoadmapObjective objective,
        Guid requestId,
        ObjectiveCancellationOutcome outcome,
        string explanation,
        CancellationToken cancellationToken
    )
    {
        Record(
            objective,
            Guid.CreateVersion7(clock.GetUtcNow()),
            "cancellation-decision",
            new ObjectiveCancellationDecision(
                requestId,
                outcome,
                explanation,
                await ActorAsync(cancellationToken),
                clock.GetUtcNow()
            )
        );
    }
}
