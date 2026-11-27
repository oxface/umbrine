using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    private sealed class ContributionWork
    {
        public required PerformanceReview Review { get; init; }
        public required ReviewParticipantRow Participant { get; init; }
        public required ReviewStageRow Stage { get; init; }
    }

    private static readonly Expression<Func<ContributionWork, bool>> PendingContribution = work =>
        work.Participant.IsActive
        && work.Review.State == PerformanceReviewState.Assessing
        && work.Stage.Position == work.Review.ActiveStage
        && !work.Stage.IsClosed
        && (work.Participant.SubmissionId == null || work.Participant.NeedsRevision);

    private static readonly Func<ContributionWork, bool> MatchesPendingContribution =
        PendingContribution.Compile();

    private static bool IsPendingContribution(
        PerformanceReview review,
        ReviewParticipantRow participant,
        ReviewStageRow stage
    ) =>
        MatchesPendingContribution(
            new()
            {
                Review = review,
                Participant = participant,
                Stage = stage,
            }
        );

    private static string ContributionPermission(bool employee) =>
        employee ? GrowthPermissions.ManageOwnRoadmap : PerformanceReviewPermissions.Contribute;

    private static bool OwnsContribution(ReviewParticipantRow participant, Admission access) =>
        access.Contribute
        && participant.UserId == access.UserId
        && participant.IsSelfAssessment == access.Employee;

    private static ReviewParticipantRow OwnParticipant(
        PerformanceReview row,
        Guid participantId,
        Admission access
    )
    {
        var participant =
            row.Participants.SingleOrDefault(x =>
                x.Id == participantId && x.IsActive && OwnsContribution(x, access)
            ) ?? throw new AccessDeniedException();
        var stage = row.Stages.Single(x => x.Key == participant.StageKey);
        if (!IsPendingContribution(row, participant, stage))
            throw new GrowthConflictException();
        return participant;
    }

    public async Task<PerformanceReviewDetail> SaveContributionAsync(
        Guid id,
        Guid participantId,
        SaveReviewContribution request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await SaveContributionCoreAsync(id, participantId, request, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    // Requires the caller's transaction; locks the review and flushes business/audit changes without committing.
    private async Task<PerformanceReviewDetail> SaveContributionCoreAsync(
        Guid id,
        Guid participantId,
        SaveReviewContribution request,
        CancellationToken cancellationToken
    )
    {
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        var participant = OwnParticipant(row, participantId, access);
        if (participant.Version != request.ExpectedVersion)
            throw new GrowthConflictException();
        ValidateFindings(row, request.Content, complete: false, consolidated: false);
        await ValidateReuseAsync(row, request.Content, cancellationToken);
        if (request.Content.Skills.Any(x => x.ExperienceConfirmation != null))
            throw new GrowthValidationException("growth.experience.confirmation-invalid");
        if (participant.NeedsRevision && participant.RequestedSkills.Length > 0)
        {
            var unchanged = participant
                .Findings.Where(x => !participant.RequestedSkills.Contains(x.SkillSlug))
                .Select(x => x.ToDetail());
            foreach (var finding in unchanged)
                if (
                    JsonSerializer.Serialize(finding)
                    != JsonSerializer.Serialize(
                        request.Content.Skills.SingleOrDefault(x =>
                            x.SkillSlug == finding.SkillSlug
                        )
                    )
                )
                    throw new GrowthValidationException("growth.review.unrelated-work-preserved");
            if (
                request.Content.Skills.Any(x =>
                    !participant.RequestedSkills.Contains(x.SkillSlug)
                    && !participant.Findings.Any(f => f.SkillSlug == x.SkillSlug)
                )
            )
                throw new GrowthValidationException("growth.review.unrelated-work-preserved");
        }

        foreach (
            var finding in participant
                .Findings.Where(x => !request.Content.Skills.Any(f => f.SkillSlug == x.SkillSlug))
                .ToArray()
        )
            participant.Findings.Remove(finding);
        foreach (var finding in request.Content.Skills)
        {
            var draft = participant.Findings.SingleOrDefault(x => x.SkillSlug == finding.SkillSlug);
            if (draft is null)
            {
                draft = new()
                {
                    OrganizationId = row.OrganizationId,
                    ParticipantId = participant.Id,
                    SkillSlug = finding.SkillSlug,
                };
                participant.Findings.Add(draft);
            }

            draft.Set(finding);
        }

        participant.OverallConclusion = request.Content.OverallConclusion;
        participant.Version++;
        audit.Stage(
            "performance-review-contribution",
            participant.Id,
            participant.Version,
            "review.contribution-saved",
            new
            {
                ReviewId = id,
                ParticipantId = participant.Id,
                Content = participant.Content(),
            }
        );
        await db.SaveChangesAsync(cancellationToken);
        var detail = await DetailAsync(row, access, cancellationToken);
        return detail;
    }

    public async Task<PerformanceReviewDetail> SubmitContributionAsync(
        Guid id,
        Guid participantId,
        SubmitReviewContribution request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        row.EnsureVersion(request.ExpectedReviewVersion);
        var participant = OwnParticipant(row, participantId, access);
        if (participant.Version != request.ExpectedVersion)
            throw new GrowthConflictException();
        ValidateFindings(row, participant.Content(), complete: true, consolidated: false);
        var submission = new ReviewSubmissionRow
        {
            OrganizationId = row.OrganizationId,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            ReviewId = id,
            ParticipantId = participantId,
            UserId = participant.UserId,
            Version = participant.Version,
            SubmittedAt = clock.GetUtcNow(),
            AfterDisclosure = participant.AfterDisclosure,
            Content = JsonSerializer.SerializeToDocument(participant.Content()),
            Scope = JsonSerializer.SerializeToDocument(
                row.Skills.Select(x => x.ToDetail()).ToArray()
            ),
        };
        db.ReviewSubmissions.Add(submission);
        participant.SubmissionId = submission.Id;
        participant.SubmittedAt = submission.SubmittedAt;
        participant.NeedsRevision = false;
        participant.RequestedSkills = [];
        participant.Version++;
        // Other participants' observed drafts stay valid when a peer submits. Only stage transitions change the review token.
        Advance(row);
        var detail = await PersistAsync(
            row,
            access,
            "review.contribution-submitted",
            "",
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    private static void Advance(PerformanceReview row)
    {
        while (row.State == PerformanceReviewState.Assessing)
        {
            var stage = row.Stages.Single(x => x.Position == row.ActiveStage);
            if (
                row.Participants.Any(x =>
                    x.IsActive
                    && x.Required
                    && x.StageKey == stage.Key
                    && (x.SubmissionId == null || x.NeedsRevision)
                )
            )
                return;
            stage.IsClosed = true;
            stage.WasDisclosed = true;
            stage.DisclosedSubmissionIds = stage
                .DisclosedSubmissionIds.Concat(
                    row.Participants.Where(x => x.StageKey == stage.Key && x.SubmissionId != null)
                        .Select(x => x.SubmissionId!.Value)
                )
                .Distinct()
                .ToArray();
            row.Version++;
            if (row.ActiveStage == row.Stages.Max(x => x.Position))
            {
                row.MoveTo(PerformanceReviewState.Consolidating);
                return;
            }

            row.ActiveStage++;
        }
    }

    private static void ValidateFindings(
        PerformanceReview row,
        ReviewContributionContent content,
        bool complete,
        bool consolidated
    )
    {
        if (
            content.OverallConclusion.Length > 16000
            || content.Skills.Count > row.Skills.Count
            || content.Skills.Select(x => x.SkillSlug).Distinct().Count() != content.Skills.Count
            || (complete && string.IsNullOrWhiteSpace(content.OverallConclusion))
        )
            throw new GrowthValidationException("growth.review.contribution-invalid");
        foreach (var finding in content.Skills)
        {
            var scope =
                row.Skills.SingleOrDefault(x => x.SkillSlug == finding.SkillSlug)
                ?? throw new GrowthValidationException("growth.review.skill-outside-scope");
            var rubric = scope.ToDetail().Rubric;
            var points =
                scope.PointKeys.Length > 0
                    ? scope.PointKeys
                    : rubric.Levels.SelectMany(x => x.Points).Select(x => x.Key).ToArray();
            if (
                !Enum.IsDefined(finding.Basis)
                || !Enum.IsDefined(finding.Outcome)
                || !Enum.IsDefined(finding.LevelDecision)
                || finding.Narrative.Length > 16000
                || finding.DeferralReason.Length > 8000
                || finding.AssessedPointKeys.Distinct().Count() != finding.AssessedPointKeys.Count
                || finding.AssessedPointKeys.Any(x => !points.Contains(x))
                || finding.LevelKey != null && !rubric.Levels.Any(x => x.Key == finding.LevelKey)
                || finding.Outcome != ReviewFindingOutcome.Demonstrated && finding.LevelKey != null
                || finding.Outcome == ReviewFindingOutcome.NotAssessed
                    && finding.AssessedPointKeys.Count > 0
                || !consolidated && finding.LevelDecision != ReviewLevelDecision.Retain
            )
                throw new GrowthValidationException("growth.review.finding-invalid");
            if (!complete)
                continue;
            if (
                finding.Outcome == ReviewFindingOutcome.Demonstrated && finding.LevelKey == null
                || finding.Outcome != ReviewFindingOutcome.NotAssessed
                    && string.IsNullOrWhiteSpace(finding.Narrative)
            )
                throw new GrowthValidationException("growth.review.assessment-incomplete");
            if (!consolidated)
                continue;
            if (
                finding.Outcome == ReviewFindingOutcome.NotAssessed
                && finding.Basis != ReviewFindingBasis.CarriedForward
                && string.IsNullOrWhiteSpace(finding.DeferralReason)
            )
                throw new GrowthValidationException("growth.review.deferral-reason-required");
            if (
                finding.LevelDecision == ReviewLevelDecision.Withdraw
                    && (
                        finding.Outcome != ReviewFindingOutcome.NotDemonstrated
                        || scope.PointKeys.Length > 0
                    )
                || finding.LevelDecision == ReviewLevelDecision.Confirm
                    && (
                        finding.Outcome != ReviewFindingOutcome.Demonstrated
                        || scope.PointKeys.Length > 0
                    )
            )
                throw new GrowthValidationException("growth.review.full-skill-decision-required");
            if (finding.LevelDecision == ReviewLevelDecision.Confirm)
            {
                var required = SkillRequirements
                    .ForLevel(rubric.Levels, finding.LevelKey!)
                    .SelectMany(x => x.Points)
                    .Select(x => x.Key);
                if (required.Any(x => !finding.AssessedPointKeys.Contains(x)))
                    throw new GrowthValidationException("growth.review.level-coverage-incomplete");
            }
        }

        if (complete && consolidated && content.Skills.Count != row.Skills.Count)
            throw new GrowthValidationException("growth.review.coverage-incomplete");
    }
}
