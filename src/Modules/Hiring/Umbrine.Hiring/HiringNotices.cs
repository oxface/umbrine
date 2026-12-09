using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring;

[WorkflowNoticeKinds(typeof(HiringNoticeKinds))]
internal sealed class HiringNotices(
    HiringDbContext db,
    CandidateAuthorization candidates,
    InterviewSessionAccess interviews,
    IOpeningPreparationService preparation,
    IHiringPipeline pipeline,
    WorkflowCorrections corrections,
    IPersonnelDirectory people,
    IBusinessPermissions permissions,
    TimeProvider clock
) : IWorkflowNoticeSource
{
    public async Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var userId = candidates.CurrentUserId;
        var notices = new List<WorkflowNotice>();
        var person = await people.FindByUserAsync(userId, cancellationToken);
        if (person is { IsAvailable: true })
            await AddOpeningNoticesAsync(person.Id, notices, cancellationToken);

        await AddInterviewNoticesAsync(userId, notices, cancellationToken);
        var considerationAccess = await candidates.GetConsiderationAccessAsync(cancellationToken);
        if (considerationAccess.CanView)
            await AddPipelineNoticesAsync(userId, considerationAccess, notices, cancellationToken);

        return notices;
    }

    private async Task AddOpeningNoticesAsync(
        Guid personId,
        List<WorkflowNotice> notices,
        CancellationToken cancellationToken
    )
    {
        var canCoordinate = await permissions.IsAllowedAsync(
            OpeningPermissions.Maintain,
            cancellationToken
        );
        var canReview = await permissions.IsAllowedAsync(
            OpeningPermissions.Review,
            cancellationToken
        );
        if (!canCoordinate && !canReview)
            return;

        var assigned = await (
            from team in db.OpeningPreparations.AsNoTracking()
            join opening in db.Openings.AsNoTracking()
                on new { team.OrganizationId, Id = team.OpeningId } equals new
                {
                    opening.OrganizationId,
                    opening.Id,
                }
            where
                (
                    canCoordinate
                    && team.CoordinatorPersonId == personId
                    && team.CoordinatorAssignedAt.HasValue
                )
                || (
                    canReview
                    && team.ReviewerPersonId == personId
                    && team.ReviewerAssignedAt.HasValue
                )
            select new
            {
                opening.Id,
                Slug = opening.CodeSlug ?? opening.Slug,
                CoordinationAt = team.CoordinatorPersonId == personId
                    ? team.CoordinatorAssignedAt
                    : null,
                ReviewAt = team.ReviewerPersonId == personId ? team.ReviewerAssignedAt : null,
            }
        ).ToArrayAsync(cancellationToken);

        foreach (var opening in assigned)
        {
            OpeningPreparationDetail details;
            try
            {
                details = await preparation.GetAsync(opening.Slug, cancellationToken);
            }
            catch (Exception exception)
                when (exception is AccessDeniedException or OpeningNotFoundException)
            {
                // The linked Opening or its source revisions are no longer available to this actor.
                continue;
            }

            var path = $"/openings/{opening.Slug}?tab=preparation";
            if (details.Status != OpeningPreparationStatus.Reviewed)
            {
                if (details.CanReview && opening.ReviewAt is { } reviewAt)
                {
                    var occurrence = StableOccurrence(
                        FormattableString.Invariant(
                            $"{reviewAt.UtcTicks}.{details.CurrentFingerprint}"
                        )
                    );
                    notices.Add(
                        new(
                            new(HiringNoticeKinds.OpeningReview, opening.Id, occurrence),
                            reviewAt,
                            WorkflowNoticePortal.Hiring,
                            path,
                            null
                        )
                    );
                }
                else if (canCoordinate && opening.CoordinationAt is { } assignedAt)
                    notices.Add(
                        new(
                            new(HiringNoticeKinds.OpeningPrepare, opening.Id, assignedAt.UtcTicks),
                            assignedAt,
                            WorkflowNoticePortal.Hiring,
                            path,
                            null
                        )
                    );
            }
            else if (
                canCoordinate
                && opening.CoordinationAt.HasValue
                && details.LastReview is { } review
                && review.ReviewedAt >= clock.GetUtcNow().AddDays(-45)
            )
            {
                notices.Add(
                    new(
                        new(
                            HiringNoticeKinds.OpeningReviewed,
                            opening.Id,
                            review.ReviewedAt.UtcTicks
                        ),
                        review.ReviewedAt,
                        WorkflowNoticePortal.Hiring,
                        path,
                        null
                    )
                );
            }
        }
    }

    private async Task AddInterviewNoticesAsync(
        Guid userId,
        List<WorkflowNotice> notices,
        CancellationToken cancellationToken
    )
    {
        var linkedIds = await interviews.SharedPersonIdsAsync(cancellationToken);
        if (linkedIds.Length == 0)
            return;

        var sessions = await InterviewSessionQueries
            .Visible(db, userId, linkedIds)
            .AsNoTracking()
            .Where(session =>
                session.OwnerId != userId
                && db.Considerations.Any(item =>
                    item.Id == session.ConsiderationId && !item.IsArchived
                )
                && (
                    session.ActivityKey == 0
                    || db.Set<HiringPipelineCase>()
                        .Any(flow =>
                            flow.ConsiderationId == session.ConsiderationId
                            && flow.State == HiringPipelineState.Active
                            && flow.Assessments.Any(item =>
                                item.SessionId == session.Id
                                && item.StagePosition == flow.StagePosition
                                && item.AssessorIds.Contains(userId)
                            )
                        )
                )
                && !db.InterviewReports.Any(report =>
                    report.SessionId == session.Id
                    && report.OwnerId == userId
                    && report.State == InterviewReportState.Completed
                )
            )
            .Select(session => new
            {
                session.Id,
                session.Slug,
                session.ClockStatus,
                SharedAt = session
                    .Participants.Where(item =>
                        item.SharedUserId == userId && linkedIds.Contains(item.PersonId)
                    )
                    .Max(item => item.SharedAt),
                FinishedAt = session.TimeSlices.Max(slice => slice.EndedAt),
                FeedbackRevision = db.InterviewReports.AsNoTracking()
                    .Where(report => report.SessionId == session.Id && report.OwnerId == userId)
                    .Select(report => (int?)report.Revision)
                    .SingleOrDefault()
                    ?? 1,
            })
            .ToArrayAsync(cancellationToken);
        foreach (var session in sessions)
        {
            if (session.SharedAt is not { } sharedAt)
                continue;

            var feedback = session.ClockStatus == InterviewClockStatus.Finished;
            var occurrence = feedback
                ? StableOccurrence(
                    FormattableString.Invariant($"{sharedAt.UtcTicks}.{session.FeedbackRevision}")
                )
                : sharedAt.UtcTicks;
            notices.Add(
                new(
                    new(
                        feedback
                            ? HiringNoticeKinds.FeedbackRequested
                            : HiringNoticeKinds.InterviewAssigned,
                        session.Id,
                        occurrence
                    ),
                    feedback ? session.FinishedAt ?? sharedAt : sharedAt,
                    WorkflowNoticePortal.Hiring,
                    feedback ? $"/interviews/{session.Slug}/report" : $"/interviews/{session.Slug}",
                    null
                )
            );
        }
    }

    private async Task AddPipelineNoticesAsync(
        Guid userId,
        ConsiderationAccess access,
        List<WorkflowNotice> notices,
        CancellationToken cancellationToken
    )
    {
        var cases = await (
            from flow in HiringPipelineAccess.NoticeCandidates(
                db.Set<HiringPipelineCase>().AsNoTracking(),
                corrections.RevisedPublicationIds(),
                userId,
                access.CanDecide
            )
            join item in db.Considerations.AsNoTracking()
                on new { flow.OrganizationId, Id = flow.ConsiderationId } equals new
                {
                    item.OrganizationId,
                    item.Id,
                }
            where !item.IsArchived
            select new
            {
                item.Id,
                item.Slug,
                flow.State,
            }
        ).ToArrayAsync(cancellationToken);
        var hiredWithPendingCorrection = await corrections.FindNoticeCasesAsync(
            cases
                .Where(item => item.State == HiringPipelineState.Hired)
                .Select(item => item.Id)
                .ToArray(),
            userId,
            cancellationToken
        );

        foreach (var item in cases)
        {
            if (
                item.State == HiringPipelineState.Hired
                && !hiredWithPendingCorrection.ContainsKey(item.Id)
            )
                continue;

            HiringPipelineDetail? details;
            try
            {
                details = await pipeline.GetAsync(item.Slug, cancellationToken);
            }
            catch (Exception exception)
                when (exception is AccessDeniedException or ConsiderationNotFoundException)
            {
                continue;
            }

            if (details is null)
                continue;

            var actions = details.AvailableActions;
            var kind =
                actions.Contains(HiringPipelineAction.KeepPriorDecision)
                || actions.Contains(HiringPipelineAction.DeclineAfterCorrection)
                    ? HiringNoticeKinds.CorrectionReview
                : actions.Contains(HiringPipelineAction.Approve)
                    ? HiringNoticeKinds.DecisionRequested
                : details.CoordinatorId == userId
                && (
                    actions.Contains(HiringPipelineAction.Advance)
                    || actions.Contains(HiringPipelineAction.SendOffer)
                    || actions.Contains(HiringPipelineAction.ConfirmHire)
                )
                    ? HiringNoticeKinds.DecisionReady
                : null;
            if (kind is null)
                continue;

            DateTimeOffset activityAt;
            if (kind == HiringNoticeKinds.CorrectionReview)
            {
                var correction =
                    item.State == HiringPipelineState.Hired
                        ? hiredWithPendingCorrection[item.Id]
                        : (
                            await corrections.FindNoticeCasesAsync(
                                [item.Id],
                                userId,
                                cancellationToken
                            )
                        ).GetValueOrDefault(item.Id);
                if (correction is null || correction.EvidenceVersion != details.EvidenceVersion)
                    continue;

                activityAt = correction.CompletedAt;
            }
            else
            {
                activityAt = details
                    .History.Select(entry => entry.OccurredAt)
                    .Concat(details.Reports.Select(report => CreatedAt(report.PublicationId)))
                    .Append(CreatedAt(item.Id))
                    .Max();
            }

            notices.Add(
                new(
                    new(kind, item.Id, Occurrence(details.EvidenceVersion)),
                    activityAt,
                    WorkflowNoticePortal.Hiring,
                    $"/considerations/{item.Slug}?tab=pipeline",
                    null
                )
            );
        }
    }

    private static long StableOccurrence(string identity) =>
        BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));

    private static DateTimeOffset CreatedAt(Guid id) =>
        DateTimeOffset.FromUnixTimeMilliseconds(Occurrence(id.ToString("N")[..12]));

    private static long Occurrence(string fingerprint) =>
        long.Parse(
            fingerprint.AsSpan(0, Math.Min(16, fingerprint.Length)),
            NumberStyles.HexNumber,
            CultureInfo.InvariantCulture
        );
}
