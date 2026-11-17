using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewDetail> PrepareSelfAssessmentAsync(
        Guid id,
        Guid participantId,
        SubmitReviewContribution request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        var participant = OwnParticipant(row, participantId, access);
        row.EnsureVersion(request.ExpectedReviewVersion);
        if (
            !access.Employee
            || !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.IncludeSources,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        if (participant.Version != request.ExpectedVersion)
            throw new GrowthConflictException();
        await AssembleSourcesAsync(row, access, cancellationToken, includeProgress: true);
        row.Version++;
        StageEvent(row, access, "review.sources-included");
        await db.SaveChangesAsync(cancellationToken);
        var sources = (
            await db
                .ReviewSources.AsNoTracking()
                .Where(x => x.ReviewId == id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(x => x.Content.Deserialize<ReviewSource>()!)
            .ToArray();
        var content = participant.Content();
        var findings = row
            .Skills.Where(scope =>
                !participant.NeedsRevision
                || participant.RequestedSkills.Length == 0
                || participant.RequestedSkills.Contains(scope.SkillSlug)
                || content.Skills.Any(finding => finding.SkillSlug == scope.SkillSlug)
            )
            .Select(scope =>
            {
                var saved = content.Skills.SingleOrDefault(finding =>
                    finding.SkillSlug == scope.SkillSlug
                );
                if (
                    saved != null
                    && (
                        !participant.NeedsRevision
                        || participant.RequestedSkills.Contains(scope.SkillSlug)
                    ) == false
                )
                    return saved;
                if (
                    saved != null
                    && (
                        saved.Outcome != ReviewFindingOutcome.NotAssessed
                        || !string.IsNullOrWhiteSpace(saved.Narrative)
                        || saved.Basis != ReviewFindingBasis.NewAssessment
                    )
                )
                    return saved;
                var material = sources
                    .Where(source =>
                        source.SkillSlug == scope.SkillSlug && source.Revision == scope.Revision
                    )
                    .GroupBy(source => (source.Kind, source.ScopeKey))
                    .Select(group =>
                        group
                            .OrderByDescending(source => source.AssessedAt)
                            .ThenByDescending(source => source.Id)
                            .First()
                    );
                var narrative = string.Join(
                    "\n\n",
                    material.Select(source =>
                        $"{source.Title} — {source.Author}, {source.AssessedAt:yyyy-MM-dd}\n{source.Description}\n"
                        + string.Join(
                            "\n",
                            source.Evidence.Select(progress =>
                                $"{progress.RecordedOn:yyyy-MM-dd}: {progress.Notes} "
                                + string.Join(
                                    "; ",
                                    progress.Evidence.Select(proof =>
                                        $"{proof.Label}: {proof.SuppliedText} {proof.Url}"
                                    )
                                )
                            )
                        )
                    )
                );
                return new ReviewSkillFinding(
                    scope.SkillSlug,
                    ReviewFindingOutcome.NotAssessed,
                    null,
                    narrative[..Math.Min(narrative.Length, 16000)],
                    [],
                    "",
                    ReviewLevelDecision.Retain
                );
            })
            .ToArray();
        var result = await SaveContributionCoreAsync(
            id,
            participantId,
            new(participant.Version, new(findings, content.OverallConclusion)),
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
