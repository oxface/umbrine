using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewDetail> ReturnAsync(
        Guid id,
        ReturnReviewWork request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Return)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedVersion);
        row.RequireOpen();
        RequireReason(request.Reason);
        if (
            row.State == PerformanceReviewState.Draft
            || request.ParticipantIds.Count == 0
            || request.SkillSlugs.Count == 0
            || request.SkillSlugs.Any(x => !row.Skills.Any(s => s.SkillSlug == x))
            || request.ParticipantIds.Any(x => !row.Participants.Any(p => p.Id == x && p.IsActive))
        )
            throw new GrowthValidationException("growth.review.return-scope-invalid");
        var selected = row.Participants.Where(x => request.ParticipantIds.Contains(x.Id)).ToArray();
        var affected = Reopen(
            row,
            selected,
            FirstStage(row, selected),
            request.SkillSlugs.ToArray()
        );
        row.Version++;
        audit.Stage(
            "performance-review-return",
            row.Id,
            row.Version,
            "review.work-returned",
            request
        );
        var detail = await PersistAsync(
            row,
            access,
            "review.work-returned",
            request.Reason,
            cancellationToken,
            affected.Select(x => x.Id).ToArray(),
            request.SkillSlugs
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    private static int FirstStage(PerformanceReview row, ReviewParticipantRow[] selected) =>
        selected.Min(x => row.Stages.Single(s => s.Key == x.StageKey).Position);

    private static void RequireCompletedStageReturn(
        PerformanceReview row,
        Admission access,
        int first
    )
    {
        if (!access.Return && row.Stages.Any(stage => stage.Position >= first && stage.IsClosed))
            throw new AccessDeniedException();
    }

    private static ReviewParticipantRow[] Reopen(
        PerformanceReview row,
        ReviewParticipantRow[] selected,
        int first,
        string[] skills
    )
    {
        var affected = selected
            .Concat(
                row.Participants.Where(x =>
                    x.IsActive
                    && x.SubmissionId != null
                    && row.Stages.Single(s => s.Key == x.StageKey).Position > first
                    && x.Findings.Any(f =>
                        skills.Contains(f.SkillSlug)
                        && f.Outcome != ReviewFindingOutcome.NotAssessed
                    )
                )
            )
            .Distinct()
            .ToArray();
        foreach (var participant in affected)
        {
            participant.NeedsRevision = true;
            // Later revisions get dated when their stage actually opens again.
            participant.ActionabilityPending = true;
            participant.Required = true;
            participant.RequestedSkills = participant
                .RequestedSkills.Concat(skills)
                .Distinct()
                .ToArray();
            participant.AfterDisclosure |= row
                .Stages.Single(s => s.Key == participant.StageKey)
                .WasDisclosed;
            participant.Version++;
        }

        foreach (var stage in row.Stages.Where(x => x.Position >= first))
            stage.IsClosed = false;
        // Returning later work cannot skip an earlier, still active stage.
        row.ActiveStage = Math.Min(row.ActiveStage, first);
        row.MoveTo(PerformanceReviewState.Assessing);
        // Reuse remains visible after disclosure; a return cannot restore independence or erase prior submissions.
        row.ConsolidationInputStamp = "";
        return affected;
    }

    public async Task<PerformanceReviewDetail> ReplaceParticipantAsync(
        Guid id,
        ReplaceReviewParticipant request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Prepare)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedVersion);
        row.RequireOpen();
        RequireReason(request.Reason);
        var previous = row.Participants.SingleOrDefault(x =>
            x.Id == request.ParticipantId && x.IsActive
        ) ?? throw new GrowthNotFoundException();
        if (previous.UserId == request.UserId)
            return await DetailAsync(row, access, cancellationToken);
        var member = await members.FindAsync(request.UserId, cancellationToken);
        if (
            member is not { IsActive: true }
            || row.Participants.Any(x =>
                x.IsActive && x.StageKey == previous.StageKey && x.UserId == request.UserId
            )
        )
            throw new GrowthValidationException("growth.review.member-unavailable");
        var subject = (await people.ListAsync(cancellationToken)).Single(x => x.Id == row.PersonId);
        if (
            previous.UserId == subject.UserId
            || await IsSubjectAccountAsync(row.PersonId, request.UserId, cancellationToken)
            || !await readiness.IsReadyAsync(
                request.UserId,
                PerformanceReviewPermissions.Contribute,
                cancellationToken
            )
        )
            throw new GrowthValidationException("growth.review.participant-not-ready");
        var stage = row.Stages.Single(s => s.Key == previous.StageKey);
        var reopensWork =
            row.State != PerformanceReviewState.Draft
            && (stage.IsClosed || previous.SubmissionId is not null);
        if (reopensWork)
            RequireCompletedStageReturn(row, access, stage.Position);

        previous.IsActive = false;
        var replacement = new ReviewParticipantRow
        {
            OrganizationId = row.OrganizationId,
            ReviewId = id,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            StageKey = previous.StageKey,
            UserId = request.UserId,
            Name = member.DisplayName,
            Required = previous.Required,
            AfterDisclosure = stage.WasDisclosed,
        };
        row.Participants.Add(replacement);
        if (reopensWork)
            Reopen(
                row,
                [replacement],
                stage.Position,
                row.Skills.Select(x => x.SkillSlug).ToArray()
            );
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.participant-replaced",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<PerformanceReviewDetail> CancelAsync(
        Guid id,
        CancelPerformanceReview request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Cancel)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedVersion);
        row.RequireOpen();
        RequireReason(request.Reason);
        await LockReviewPersonAsync(row.PersonId, cancellationToken);
        row.MoveTo(PerformanceReviewState.Cancelled);
        await PublishCancelledRequestNoticeAsync(row.Id, cancellationToken);
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.cancelled",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }
}
