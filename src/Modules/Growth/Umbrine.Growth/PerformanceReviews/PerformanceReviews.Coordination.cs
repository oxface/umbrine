using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewDetail> ChangeResponsibilitiesAsync(
        Guid id,
        ChangeReviewResponsibilities request,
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
        var subject = (await people.ListAsync(cancellationToken)).Single(x => x.Id == row.PersonId);
        if (
            request.CoordinatorUserIds.Count > 100
            || request.ConsolidatorUserId == subject.UserId
            || request.ApproverUserId == subject.UserId
            || request.CoordinatorUserIds.Any(x => x == subject.UserId)
            || !await readiness.IsReadyAsync(
                request.ConsolidatorUserId,
                PerformanceReviewPermissions.Consolidate,
                cancellationToken
            )
            || !await readiness.IsReadyAsync(
                request.ApproverUserId,
                PerformanceReviewPermissions.Approve,
                cancellationToken
            )
        )
            throw new GrowthValidationException("growth.review.independent-reviewers-required");
        foreach (var coordinator in request.CoordinatorUserIds)
            if (await members.FindAsync(coordinator, cancellationToken) is not { IsActive: true })
                throw new GrowthValidationException("growth.review.member-unavailable");
        row.AssignDecisionMakers(request.ConsolidatorUserId, request.ApproverUserId);
        row.CoordinatorUserIds = request.CoordinatorUserIds.Distinct().ToArray();
        row.Version++;
        audit.Stage(
            "performance-review-responsibilities",
            id,
            row.Version,
            "review.responsibilities-changed",
            request
        );
        var detail = await PersistAsync(
            row,
            access,
            "review.responsibilities-changed",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<PerformanceReviewDetail> AddAssessorAsync(
        Guid id,
        AddReviewAssessor request,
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
        var subject = (await people.ListAsync(cancellationToken)).Single(x => x.Id == row.PersonId);
        var stage = row.Stages.SingleOrDefault(x => x.Key == request.StageKey)
            ?? throw new GrowthNotFoundException();
        if (
            request.UserId == subject.UserId
            || row.Participants.Any(x =>
                x.IsActive
                && x.StageKey == stage.Key
                && (x.UserId == request.UserId || x.IsSelfAssessment)
            )
            || !await readiness.IsReadyAsync(
                request.UserId,
                PerformanceReviewPermissions.Contribute,
                cancellationToken
            )
        )
            throw new GrowthValidationException("growth.review.participant-not-ready");
        var member = await members.FindAsync(request.UserId, cancellationToken)
            ?? throw new GrowthValidationException("growth.review.member-unavailable");
        if (stage.IsClosed && request.Required)
            RequireCompletedStageReturn(row, access, stage.Position);

        var participant = new ReviewParticipantRow
        {
            OrganizationId = row.OrganizationId,
            ReviewId = id,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            StageKey = stage.Key,
            UserId = member.UserId,
            Name = member.DisplayName,
            Required = request.Required,
            AfterDisclosure = stage.WasDisclosed,
        };
        row.Participants.Add(participant);
        if (stage.IsClosed && request.Required)
            Reopen(
                row,
                [participant],
                stage.Position,
                row.Skills.Select(x => x.SkillSlug).ToArray()
            );
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.assessor-added",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<PerformanceReviewDetail> RemoveParticipantAsync(
        Guid id,
        RemoveReviewParticipant request,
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
        var participant = row.Participants.SingleOrDefault(x => x.Id == request.ParticipantId)
            ?? throw new GrowthNotFoundException();
        if (!participant.IsActive)
            return await DetailAsync(row, access, cancellationToken);
        participant.IsActive = false;
        participant.Version++;
        row.ConsolidationInputStamp = "";
        if (row.State == PerformanceReviewState.Assessing)
            Advance(row);
        else if (row.State == PerformanceReviewState.AwaitingApproval)
            row.MoveTo(PerformanceReviewState.Consolidating);
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.participant-removed",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<PerformanceReviewDetail> ChangeScopeAsync(
        Guid id,
        ChangeReviewScope request,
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
        if (request.Skills.Count == 0)
            throw new GrowthValidationException("growth.review.preparation-incomplete");
        ValidatePreparation(Preparation(row) with { Skills = request.Skills });
        var prior = row.Skills.Select(x => x.ToDetail()).ToArray();
        var changed = prior
            .Where(old =>
                !request.Skills.Any(current =>
                    current.SkillSlug == old.SkillSlug
                    && current.Revision == old.Revision
                    && current.TargetLevelKey == old.TargetLevelKey
                    && current.PointKeys.Order().SequenceEqual(old.PointKeys.Order())
                )
            )
            .Select(x => x.SkillSlug)
            .Concat(
                request
                    .Skills.Where(x => !prior.Any(old => old.SkillSlug == x.SkillSlug))
                    .Select(x => x.SkillSlug)
            )
            .Distinct()
            .ToArray();
        if (changed.Length == 0)
            return await DetailAsync(row, access, cancellationToken);
        var revisionSkills = changed
            .Where(x => request.Skills.Any(s => s.SkillSlug == x))
            .ToArray();
        var addedSkills = request.Skills.Any(x => !prior.Any(old => old.SkillSlug == x.SkillSlug));
        var affected = row
            .Participants.Where(x =>
                x.IsActive
                && x.SubmissionId != null
                && revisionSkills.Length > 0
                && (addedSkills || x.Findings.Any(f => revisionSkills.Contains(f.SkillSlug)))
            )
            .ToArray();
        int? first =
            row.State != PerformanceReviewState.Draft && affected.Length > 0
                ? FirstStage(row, affected)
                : null;
        if (first.HasValue)
            RequireCompletedStageReturn(row, access, first.Value);

        await PinScopeAsync(row, request.Skills, cancellationToken);
        audit.Stage(
            "performance-review-scope",
            id,
            row.Version + 1,
            "review.scope-changed",
            new
            {
                Before = prior,
                After = row.Skills.Select(x => x.ToDetail()).ToArray(),
                request.Reason,
            }
        );
        foreach (var participant in row.Participants.Where(x => x.IsActive))
        {
            foreach (
                var finding in participant
                    .Findings.Where(x => changed.Contains(x.SkillSlug))
                    .ToArray()
            )
            {
                // Keep author wording as draft context. Submitted content and its original rubric remain immutable.
                audit.Stage(
                    "performance-review-contribution",
                    participant.Id,
                    participant.Version,
                    "review.scope-context-retained",
                    participant.Content()
                );
                if (!row.Skills.Any(x => x.SkillSlug == finding.SkillSlug))
                    participant.Findings.Remove(finding);
                else
                {
                    finding.Outcome = ReviewFindingOutcome.NotAssessed;
                    finding.LevelKey = null;
                    finding.AssessedPointKeys = [];
                    finding.LevelDecision = ReviewLevelDecision.Retain;
                }
            }

            participant.Version++;
        }

        if (first is { } position)
            Reopen(row, affected, position, revisionSkills);
        else if (row.State == PerformanceReviewState.AwaitingApproval)
            row.MoveTo(PerformanceReviewState.Consolidating);
        foreach (var finding in row.Findings.Where(x => changed.Contains(x.SkillSlug)).ToArray())
            row.Findings.Remove(finding);
        row.SourceVersion++;
        row.ConsolidationInputStamp = "";
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.scope-changed",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }
}
