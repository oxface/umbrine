using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewDetail> SaveConsolidationAsync(
        Guid id,
        SaveReviewConsolidation request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SaveConsolidationCoreAsync(id, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    // Requires the caller's transaction; locks the review and flushes business/audit changes without committing.
    private async Task<PerformanceReviewDetail> SaveConsolidationCoreAsync(
        Guid id,
        SaveReviewConsolidation request,
        CancellationToken cancellationToken
    )
    {
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Consolidate)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedReviewVersion);
        if (
            row.State != PerformanceReviewState.Consolidating
            || row.ConsolidationVersion != request.ExpectedVersion
        )
            throw new GrowthConflictException();
        ValidateFindings(row, request.Content, complete: false, consolidated: true);
        await ValidateReuseAsync(row, request.Content, cancellationToken);
        await ValidateExperienceAsync(row, request.Content, cancellationToken);
        foreach (
            var finding in row
                .Findings.Where(x => !request.Content.Skills.Any(f => f.SkillSlug == x.SkillSlug))
                .ToArray()
        )
            row.Findings.Remove(finding);
        foreach (var value in request.Content.Skills)
        {
            var finding = row.Findings.SingleOrDefault(x => x.SkillSlug == value.SkillSlug);
            if (finding is null)
            {
                finding = new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    SkillSlug = value.SkillSlug,
                };
                row.Findings.Add(finding);
            }

            finding.Set(value);
        }

        row.OverallConclusion = request.Content.OverallConclusion;
        row.ConsolidationInputStamp = InputStamp(row);
        row.ConsolidationVersion++;
        audit.Stage(
            "performance-review-consolidation",
            row.Id,
            row.ConsolidationVersion,
            "review.consolidation-saved",
            new { Content = request.Content, row.ConsolidationInputStamp }
        );
        await db.SaveChangesAsync(cancellationToken);
        var detail = await DetailAsync(row, access, cancellationToken);
        return detail;
    }

    public async Task<PerformanceReviewDetail> SubmitConsolidationAsync(
        Guid id,
        SubmitReviewConsolidation request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Consolidate)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedReviewVersion);
        if (
            row.State != PerformanceReviewState.Consolidating
            || row.ConsolidationVersion != request.ExpectedVersion
        )
            throw new GrowthConflictException();
        await ValidateConsolidationAsync(row, cancellationToken);
        row.MoveTo(PerformanceReviewState.AwaitingApproval);
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.approval-requested",
            "",
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    private async Task ValidateConsolidationAsync(
        PerformanceReview row,
        CancellationToken cancellationToken
    )
    {
        if (
            row.ConsolidationInputStamp != InputStamp(row)
            || row.Participants.Any(x =>
                x.IsActive && x.Required && (x.SubmissionId == null || x.NeedsRevision)
            )
        )
            throw new GrowthConflictException();
        await ValidateReuseAsync(
            row,
            new(
                row.Findings.Select(finding => finding.ToDetail()).ToArray(),
                row.OverallConclusion
            ),
            cancellationToken,
            requireCarriedDeferrals: true
        );
        await ValidateExperienceAsync(
            row,
            new(row.Findings.Select(x => x.ToDetail()).ToArray(), row.OverallConclusion),
            cancellationToken
        );
        var retained = await RetainedPointJudgmentsAsync(row, cancellationToken);
        var carried = retained
            .Where(x =>
                x.Outcome == ObjectiveFindingOutcome.Demonstrated
                && !retained.Any(other =>
                    other.SkillSlug == x.SkillSlug
                    && other.Revision == x.Revision
                    && other.PointKey == x.PointKey
                    && other.Outcome == ObjectiveFindingOutcome.Gap
                )
            )
            .ToArray();
        var effective = row
            .Findings.Select(x => x.ToDetail())
            .Select(finding =>
                finding.Outcome == ReviewFindingOutcome.Demonstrated
                    ? finding with
                    {
                        AssessedPointKeys = finding
                            .AssessedPointKeys.Concat(
                                carried
                                    .Where(x => x.SkillSlug == finding.SkillSlug)
                                    .Select(x => x.PointKey!)
                            )
                            .Distinct()
                            .ToArray(),
                    }
                    : finding
            )
            .ToArray();
        ValidateFindings(
            row,
            new(effective, row.OverallConclusion),
            complete: true,
            consolidated: true
        );
        await ValidateExperienceThresholdsAsync(row, cancellationToken);
        // Self-assessment is context, not independent support for an official level decision.
        var ids = row
            .Participants.Where(x =>
                !x.IsSelfAssessment && x.SubmissionId != null && !x.NeedsRevision
            )
            .Select(x => x.SubmissionId!.Value)
            .ToArray();
        var submissions = await db
            .ReviewSubmissions.AsNoTracking()
            .Where(x => x.ReviewId == row.Id && ids.Contains(x.Id))
            .ToArrayAsync(cancellationToken);
        var observations = submissions
            .SelectMany(submission =>
            {
                var scope = submission.Scope.Deserialize<ReviewSkillScope[]>()!;
                return submission
                    .Content.Deserialize<ReviewContributionContent>()!
                    .Skills.Where(finding =>
                        scope.Any(old =>
                            old.SkillSlug == finding.SkillSlug
                            && row.Skills.Any(current =>
                                current.SkillSlug == old.SkillSlug
                                && current.Revision == old.Revision
                            )
                        )
                    );
            })
            .ToArray();
        var fullFailures = submissions
            .SelectMany(submission =>
            {
                var scope = submission.Scope.Deserialize<ReviewSkillScope[]>()!;
                return submission
                    .Content.Deserialize<ReviewContributionContent>()!
                    .Skills.Where(finding =>
                        finding.Outcome == ReviewFindingOutcome.NotDemonstrated
                        && scope.Any(old =>
                            old.SkillSlug == finding.SkillSlug
                            && old.PointKeys.Count == 0
                            && row.Skills.Any(current =>
                                current.SkillSlug == old.SkillSlug
                                && current.Revision == old.Revision
                            )
                        )
                    );
            })
            .ToArray();
        foreach (
            var finding in row.Findings.Where(x => x.Outcome != ReviewFindingOutcome.NotAssessed)
        )
        {
            var assessed = observations
                .Where(x =>
                    x.SkillSlug == finding.SkillSlug
                    && x.Outcome != ReviewFindingOutcome.NotAssessed
                )
                .ToArray();
            var retainedSupport =
                finding.Outcome == ReviewFindingOutcome.NotDemonstrated
                    ? retained.Where(x => x.Outcome == ObjectiveFindingOutcome.Gap).ToArray()
                    : carried;
            if (
                assessed.Length == 0 && !retainedSupport.Any(x => x.SkillSlug == finding.SkillSlug)
                || finding.AssessedPointKeys.Any(point =>
                    !assessed.Any(x => x.AssessedPointKeys.Contains(point))
                    && !retainedSupport.Any(x =>
                        x.SkillSlug == finding.SkillSlug && x.PointKey == point
                    )
                )
            )
                throw new GrowthValidationException("growth.review.coverage-incomplete");
            var scope = row.Skills.Single(x => x.SkillSlug == finding.SkillSlug);
            if (
                scope.PointKeys.Any(point =>
                    !assessed.Any(x => x.AssessedPointKeys.Contains(point))
                    && !retained.Any(x => x.SkillSlug == finding.SkillSlug && x.PointKey == point)
                ) && string.IsNullOrWhiteSpace(finding.DeferralReason)
            )
                throw new GrowthValidationException("growth.review.deferral-reason-required");
            if (
                finding.LevelDecision == ReviewLevelDecision.Withdraw
                && !fullFailures.Any(x => x.SkillSlug == finding.SkillSlug)
            )
                throw new GrowthValidationException("growth.review.withdrawal-not-supported");
        }
    }

    public async Task<PerformanceReviewDetail> DecideAsync(
        Guid id,
        DecidePerformanceReview request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (!access.Approve)
            throw new AccessDeniedException();
        row.EnsureVersion(request.ExpectedVersion);
        if (
            row.State != PerformanceReviewState.AwaitingApproval
            || row.ConsolidationVersion != request.ConsolidationVersion
        )
            throw new GrowthConflictException();
        if (!request.Approve)
        {
            RequireReason(request.Reason);
            row.MoveTo(PerformanceReviewState.Consolidating);
        }
        else
        {
            await ValidateConsolidationAsync(row, cancellationToken);
            await LockReviewPersonAsync(row.PersonId, cancellationToken);
            await CompletePlannedReviewMeetingAsync(row.PersonId, cancellationToken);
            row.MoveTo(PerformanceReviewState.Closed);
            row.ClosedAt = clock.GetUtcNow();
            await PublishReviewResultNoticeAsync(row, cancellationToken);
            await ConfirmExperienceAsync(row, cancellationToken);
            foreach (
                var finding in row.Findings.Where(x =>
                    x.LevelDecision != ReviewLevelDecision.Retain
                )
            )
            {
                var scope = row.Skills.Single(x => x.SkillSlug == finding.SkillSlug);
                var level = scope
                    .ToDetail()
                    .Rubric.Levels.SingleOrDefault(x => x.Key == finding.LevelKey);
                db.ReviewLevelOutcomes.Add(
                    new()
                    {
                        OrganizationId = row.OrganizationId,
                        ReviewId = id,
                        PersonId = row.PersonId,
                        SkillSlug = scope.SkillSlug,
                        SkillName = scope.Name,
                        Revision = scope.Revision,
                        LevelKey =
                            finding.LevelDecision == ReviewLevelDecision.Confirm
                                ? level!.Key
                                : null,
                        LevelLabel =
                            finding.LevelDecision == ReviewLevelDecision.Confirm
                                ? level!.Label
                                : null,
                        IsWithdrawn = finding.LevelDecision == ReviewLevelDecision.Withdraw,
                        ConfirmedAt = row.ClosedAt.Value,
                    }
                );
            }

            audit.Stage(
                "performance-review-result",
                row.Id,
                row.ConsolidationVersion,
                "review.result-approved",
                new
                {
                    Scope = row.Skills.Select(x => x.ToDetail()).ToArray(),
                    Findings = row.Findings.Select(x => x.ToDetail()).ToArray(),
                    row.OverallConclusion,
                    row.ClosedAt,
                }
            );
        }

        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            request.Approve ? "review.approved-and-closed" : "review.consolidation-returned",
            request.Reason,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    private async Task<ReviewSource[]> RetainedPointJudgmentsAsync(
        PerformanceReview row,
        CancellationToken cancellationToken
    )
    {
        var rows = await db
            .ReviewSources.AsNoTracking()
            .Where(x => x.ReviewId == row.Id)
            .ToArrayAsync(cancellationToken);
        return rows.Select(x => x.Content.Deserialize<ReviewSource>()!)
            .Where(x =>
                x.Kind == "roadmap-finding"
                && x.PointKey != null
                && x.Outcome is ObjectiveFindingOutcome.Demonstrated or ObjectiveFindingOutcome.Gap
                && row.Skills.Any(s => s.SkillSlug == x.SkillSlug && s.Revision == x.Revision)
            )
            .GroupBy(x => new
            {
                x.ScopeKey,
                x.SkillSlug,
                x.Revision,
                x.PointKey,
            })
            .SelectMany(g => g.Where(x => x.AssessedAt == g.Max(item => item.AssessedAt)))
            .ToArray();
    }

    private static void RequireReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 8000)
            throw new GrowthValidationException("growth.review.reason-required");
    }
}
