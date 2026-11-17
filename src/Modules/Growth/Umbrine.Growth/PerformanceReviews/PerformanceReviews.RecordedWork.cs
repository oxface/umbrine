using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Experience;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<ReviewRecordedWork> RecordedWorkAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var review = await GetAsync(id, cancellationToken);
        var result = RecordedWork(review);
        if (!review.CanIncludeSources)
            return result;
        try
        {
            var row = await RequiredAsync(id, cancellationToken);
            var access = await AdmitAsync(row, cancellationToken);
            var records = await practicalExperience.SourcesAsync(
                access.Employee ? null : row.PersonSlug,
                cancellationToken
            );
            return result with
            {
                NewExperienceAvailable = records.Any(record =>
                    record.Content.Skills.Any(skill =>
                        review.Skills.Any(scope => scope.SkillSlug == skill.SkillSlug)
                        && !review.Sources.Any(source =>
                            source.OriginKey
                            == $"experience:{record.EntryId:D}:{record.Version}:{skill.SkillSlug}"
                        )
                    )
                ),
            };
        }
        catch (Exception error) when (error is AccessDeniedException or GrowthNotFoundException)
        {
            return result;
        }
    }

    private static ReviewRecordedWork RecordedWork(PerformanceReviewDetail review)
    {
        var proposals = new List<ReviewExperienceProposal>();
        if (review.ExperiencePolicy is { } policy)
            foreach (var skill in review.Skills)
            {
                var sources = review
                    .Sources.Where(x =>
                        x.SkillSlug == skill.SkillSlug && x.Experience is { Records.Count: > 0 }
                    )
                    .ToArray();
                if (sources.Length == 0)
                    continue;
                var total = ExperienceMath.Calculate(
                    skill.SkillSlug,
                    skill.Name,
                    sources.SelectMany(x => x.Experience!.Records),
                    policy
                );
                var prior = review
                    .Sources.Where(x =>
                        x.SkillSlug == skill.SkillSlug && x.Kind == "confirmed-experience"
                    )
                    .OrderByDescending(x => x.AssessedAt)
                    .FirstOrDefault()
                    ?.Experience;
                proposals.Add(
                    new(
                        skill.SkillSlug,
                        skill.Name,
                        prior?.ConfirmedXp,
                        prior?.ActiveMonthsPerXp,
                        total.ActiveMonths,
                        total.Xp!.Value,
                        sources.Select(x => x.Id).ToArray()
                    )
                );
            }

        var key = Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        review.ExperiencePolicy,
                        review.Skills,
                        Sources = review.Sources,
                        Proposals = proposals,
                    },
                    JsonSerializerOptions.Web
                )
            )
        );
        return new(key, false, proposals);
    }

    public async Task<PerformanceReviewDetail> ApplyExperienceProposalsAsync(
        Guid id,
        ApplyReviewExperienceProposals request,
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
        var detail = await DetailAsync(row, access, cancellationToken);
        var work = RecordedWork(detail);
        if (work.SourceKey != request.SourceKey)
            throw new GrowthConflictException();
        if (
            request.SkillSlugs.Count == 0
            || request.SkillSlugs.Distinct().Count() != request.SkillSlugs.Count
            || request.SkillSlugs.Any(slug => !work.Experience.Any(x => x.SkillSlug == slug))
        )
            throw new GrowthValidationException("growth.experience.confirmation-invalid");
        var findings = detail.Consolidation!.Content.Skills.ToDictionary(x => x.SkillSlug);
        foreach (
            var proposal in work.Experience.Where(x => request.SkillSlugs.Contains(x.SkillSlug))
        )
        {
            var finding =
                findings.GetValueOrDefault(proposal.SkillSlug)
                ?? new(
                    proposal.SkillSlug,
                    ReviewFindingOutcome.NotAssessed,
                    null,
                    "",
                    [],
                    "",
                    ReviewLevelDecision.Retain
                );
            findings[proposal.SkillSlug] = finding with
            {
                ExperienceConfirmation = new(proposal.SourceIds),
            };
        }

        var result = await SaveConsolidationCoreAsync(
            id,
            new(
                row.Version,
                row.ConsolidationVersion,
                new(findings.Values.ToArray(), row.OverallConclusion)
            ),
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
