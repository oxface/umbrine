using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.AssessorCapabilities;

/// <summary>Resolves a linked person's shareable reference metadata from finalized Growth records.</summary>
internal sealed class AssessorEvidenceSources(GrowthDbContext db, IBusinessPermissions permissions)
{
    internal async Task<IReadOnlyList<AssessorEvidenceChoice>> ListAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var closed = db
            .PerformanceReviews.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(review => review.State == PerformanceReviewState.Closed);
        var own = closed.Where(review =>
            review.PersonId == personId && !review.EmployeePreparationPrivate
        );
        var levels = await (
            from outcome in db.ReviewLevelOutcomes.AsNoTracking()
            join review in own on outcome.ReviewId equals review.Id
            where outcome.PersonId == personId && !outcome.IsWithdrawn && outcome.LevelKey != null
            select new AssessorEvidenceChoice(
                new(AssessorEvidenceKind.ConfirmedSkill, outcome.ReviewId, outcome.SkillSlug),
                new(
                    AssessorEvidenceKind.ConfirmedSkill,
                    outcome.SkillSlug,
                    outcome.SkillName,
                    outcome.Revision,
                    outcome.ConfirmedAt
                ),
                outcome.ReviewId
            )
        ).ToArrayAsync(cancellationToken);
        var experience = await (
            from confirmed in db.ConfirmedExperience.AsNoTracking()
            join review in own on confirmed.ReviewId equals review.Id
            join scope in db.Set<ReviewScopeRow>().AsNoTracking()
                on new { confirmed.ReviewId, confirmed.SkillSlug } equals new
                {
                    scope.ReviewId,
                    scope.SkillSlug,
                }
            select new AssessorEvidenceChoice(
                new(
                    AssessorEvidenceKind.ConfirmedExperience,
                    confirmed.ReviewId,
                    confirmed.SkillSlug
                ),
                new(
                    AssessorEvidenceKind.ConfirmedExperience,
                    confirmed.SkillSlug,
                    scope.Name,
                    scope.Revision,
                    confirmed.ConfirmedAt
                ),
                confirmed.ReviewId
            )
        ).ToArrayAsync(cancellationToken);
        var results = new List<AssessorEvidenceChoice>(levels.Length + experience.Length);
        results.AddRange(levels);
        results.AddRange(experience);

        if (
            await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Contribute,
                cancellationToken
            )
        )
        {
            var contributions = await (
                from participant in db.ReviewParticipants.AsNoTracking().IgnoreAutoIncludes()
                join submission in db.ReviewSubmissions.AsNoTracking()
                    on participant.SubmissionId equals (Guid?)submission.Id
                join review in closed on participant.ReviewId equals review.Id
                where
                    participant.UserId == userId
                    && participant.IsActive
                    && !participant.IsSelfAssessment
                    && review.PersonId != personId
                    && submission.UserId == userId
                    && submission.ParticipantId == participant.Id
                    && submission.ReviewId == review.Id
                select submission
            ).ToArrayAsync(cancellationToken);
            foreach (var source in contributions)
            {
                var scope = source.Scope.Deserialize<ReviewSkillScope[]>()!;
                var findings = source
                    .Content.Deserialize<ReviewContributionContent>()!
                    .Skills.Where(finding => finding.Outcome != ReviewFindingOutcome.NotAssessed)
                    .Select(finding => finding.SkillSlug)
                    .ToHashSet(StringComparer.Ordinal);
                results.AddRange(
                    scope
                        .Where(skill => findings.Contains(skill.SkillSlug))
                        .Select(skill => new AssessorEvidenceChoice(
                            new(AssessorEvidenceKind.PriorContribution, source.Id, skill.SkillSlug),
                            new(
                                AssessorEvidenceKind.PriorContribution,
                                skill.SkillSlug,
                                skill.Name,
                                skill.Revision,
                                source.SubmittedAt
                            ),
                            source.ReviewId
                        ))
                );
            }
        }

        return results
            .OrderByDescending(choice => choice.Summary.RecordedAt)
            .ThenBy(choice => choice.Summary.SkillName)
            .ThenBy(choice => choice.Reference.Kind)
            .ThenBy(choice => choice.Reference.SourceId)
            .ThenBy(choice => choice.Reference.SkillSlug)
            .ToArray();
    }
}
