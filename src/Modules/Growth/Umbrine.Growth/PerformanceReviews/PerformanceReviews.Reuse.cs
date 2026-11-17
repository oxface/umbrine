using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    private async Task ValidateReuseAsync(
        PerformanceReview row,
        ReviewContributionContent content,
        CancellationToken cancellationToken,
        bool requireCarriedDeferrals = false
    )
    {
        var sources = (
            await db
                .ReviewSources.AsNoTracking()
                .Where(x => x.ReviewId == row.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(x => x.Content.Deserialize<ReviewSource>()!)
            .ToDictionary(x => x.Id);
        foreach (var finding in content.Skills)
        {
            if (finding.Basis == ReviewFindingBasis.NewAssessment)
            {
                if (finding.PriorSourceId != null)
                    throw new GrowthValidationException("growth.review.reuse-invalid");
                continue;
            }

            var scope = row.Skills.Single(x => x.SkillSlug == finding.SkillSlug);
            if (
                finding.PriorSourceId is not { } sourceId
                || !sources.TryGetValue(sourceId, out var source)
                || source.SkillSlug != finding.SkillSlug
                || source.Revision != scope.Revision
                || source.Kind is not ("standing" or "provisional-baseline")
                || source.LevelKey == null
            )
                throw new GrowthValidationException("growth.review.reuse-invalid");
            if (
                finding.Basis == ReviewFindingBasis.CarriedForward
                && (
                    finding.Outcome != ReviewFindingOutcome.NotAssessed
                    || finding.LevelKey != null
                    || finding.AssessedPointKeys.Count != 0
                    || finding.LevelDecision != ReviewLevelDecision.Retain
                )
            )
                throw new GrowthValidationException("growth.review.reuse-invalid");
            if (
                requireCarriedDeferrals
                && finding.Basis == ReviewFindingBasis.CarriedForward
                && source.Kind == "provisional-baseline"
                && string.IsNullOrWhiteSpace(finding.DeferralReason)
            )
                throw new GrowthValidationException("growth.review.deferral-reason-required");
            if (
                finding.Basis == ReviewFindingBasis.Reaffirmed
                && (
                    finding.Outcome != ReviewFindingOutcome.Demonstrated
                    || finding.LevelKey != source.LevelKey
                )
            )
                throw new GrowthValidationException("growth.review.reuse-invalid");
        }
    }
}
