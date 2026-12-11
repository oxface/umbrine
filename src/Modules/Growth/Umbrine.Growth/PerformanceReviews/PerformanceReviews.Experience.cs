using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Experience;
using Umbrine.Growth.Framework;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    private async Task IncludeExperienceAsync(
        PerformanceReview row,
        Admission access,
        Action<string, ReviewSource> add,
        CancellationToken cancellationToken
    )
    {
        if (
            row.ExperiencePolicy is null
            && await ExperiencePolicies.CurrentAsync(db, cancellationToken) is { } policy
        )
        {
            row.ExperiencePolicy = JsonSerializer.SerializeToDocument(policy);
            row.SourceVersion++;
        }

        // Both reads are scoped to the review's skills in SQL; other skills' work is never loaded.
        var scope = row.Skills.Select(x => x.SkillSlug).ToArray();
        foreach (
            var result in await PracticalExperience.ConfirmedAsync(
                db,
                row.PersonId,
                scope,
                cancellationToken
            )
        )
        {
            var skill = row.Skills.Single(x => x.SkillSlug == result.SkillSlug);
            var key = $"confirmed-experience:{result.ReviewId:D}:{skill.SkillSlug}";
            add(
                key,
                new(
                    Guid.CreateVersion7(clock.GetUtcNow()),
                    "confirmed-experience",
                    skill.SkillSlug,
                    skill.Revision,
                    null,
                    null,
                    result.SkillName,
                    $"{result.ActiveMonths} active months; {result.Xp} XP under policy revision {result.Policy.Revision}",
                    "Approved performance review",
                    result.ConfirmedAt,
                    null,
                    [],
                    key,
                    result.ReviewId.ToString("D"),
                    new(result.Sources, result.Xp, result.Policy.ActiveMonthsPerXp)
                )
            );
        }

        ExperienceSnapshot[] records;
        try
        {
            records = await practicalExperience.SourcesAsync(
                access.Employee ? null : row.PersonSlug,
                scope,
                cancellationToken
            );
        }
        catch (Exception error) when (error is AccessDeniedException or GrowthNotFoundException)
        {
            return;
        }

        foreach (var record in records)
        foreach (var skill in record.Content.Skills)
        {
            // A read entry estimates at least one scoped skill; its other estimates are skipped here.
            var included = row.Skills.SingleOrDefault(x => x.SkillSlug == skill.SkillSlug);
            if (included is null)
                continue;
            var key = $"experience:{record.EntryId:D}:{record.Version}:{skill.SkillSlug}";
            // A per-skill source excludes unrelated skill estimates while retaining its actual work context/evidence.
            var snapshot = record with { Content = record.Content with { Skills = [skill] } };
            var evidence = new RoadmapProgressEntry(
                key,
                record.Content.EndsOn,
                record.Content.Responsibilities,
                record.Content.Evidence
            );
            add(
                key,
                new(
                    Guid.CreateVersion7(clock.GetUtcNow()),
                    "experience",
                    skill.SkillSlug,
                    included.Revision,
                    null,
                    null,
                    record.Content.Title,
                    $"{record.Content.Context}\n{record.Content.StartsOn:yyyy-MM-dd}–{record.Content.EndsOn:yyyy-MM-dd}; {skill.ActiveMonths} estimated active months.\n{record.Content.Frequency}\n{record.Content.Responsibilities}",
                    row.PersonName,
                    new DateTimeOffset(
                        record.Content.EndsOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                    ),
                    null,
                    [evidence],
                    key,
                    record.EntryId.ToString("D"),
                    new([snapshot])
                )
            );
        }
    }

    private static ReviewExperienceCalculation[] CalculateExperience(
        PerformanceReview row,
        ReviewSource[] sources
    )
    {
        if (row.ExperiencePolicy?.Deserialize<ExperiencePolicy>() is not { } policy)
            return [];
        return row
            .Findings.Select(x => x.ToDetail())
            .Where(x => x.ExperienceConfirmation != null)
            .Select(finding =>
            {
                var selected = finding.ExperienceConfirmation!.SourceIds;
                var records = sources
                    .Where(x =>
                        selected.Contains(x.Id)
                        && x.SkillSlug == finding.SkillSlug
                        && x.Experience != null
                    )
                    .SelectMany(x => x.Experience!.Records);
                var total = ExperienceMath.Calculate(
                    finding.SkillSlug,
                    row.Skills.Single(x => x.SkillSlug == finding.SkillSlug).Name,
                    records,
                    policy
                );
                return new ReviewExperienceCalculation(
                    finding.SkillSlug,
                    total.ActiveMonths,
                    total.Xp!.Value,
                    selected
                );
            })
            .ToArray();
    }

    private async Task ValidateExperienceAsync(
        PerformanceReview row,
        ReviewContributionContent content,
        CancellationToken cancellationToken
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
        foreach (var finding in content.Skills.Where(x => x.ExperienceConfirmation != null))
        {
            var ids = finding.ExperienceConfirmation!.SourceIds;
            if (
                row.ExperiencePolicy is null
                || ids.Count > 1000
                || ids.Distinct().Count() != ids.Count
                || ids.Any(id =>
                    !sources.TryGetValue(id, out var source)
                    || source.SkillSlug != finding.SkillSlug
                    || source.Experience is null
                    || source.Kind is not ("experience" or "confirmed-experience")
                )
            )
                throw new GrowthValidationException("growth.experience.confirmation-invalid");
        }
    }

    private async Task ValidateExperienceThresholdsAsync(
        PerformanceReview row,
        CancellationToken cancellationToken
    )
    {
        var sources = (
            await db
                .ReviewSources.AsNoTracking()
                .Where(x => x.ReviewId == row.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(x => x.Content.Deserialize<ReviewSource>()!)
            .ToArray();
        var proposed = CalculateExperience(row, sources);
        var confirmed = await PracticalExperience.ConfirmedAsync(
            db,
            row.PersonId,
            row.Findings.Where(x => x.LevelDecision == ReviewLevelDecision.Confirm)
                .Select(x => x.SkillSlug)
                .ToArray(),
            cancellationToken
        );
        var policy = row.ExperiencePolicy?.Deserialize<ExperiencePolicy>();
        foreach (
            var finding in row.Findings.Where(x => x.LevelDecision == ReviewLevelDecision.Confirm)
        )
        {
            var rubric = row.Skills.Single(x => x.SkillSlug == finding.SkillSlug).ToDetail().Rubric;
            var required = SkillRequirements
                .ForLevel(rubric.Levels, finding.LevelKey!)
                .SelectMany(x => x.Points)
                .Where(x => x.RequiredXp.HasValue)
                .Select(x => x.RequiredXp!.Value)
                .DefaultIfEmpty(0)
                .Max();
            if (required == 0)
                continue;
            var xp = proposed.SingleOrDefault(x => x.SkillSlug == finding.SkillSlug)?.Xp
                ?? confirmed
                    .SingleOrDefault(x =>
                        x.SkillSlug == finding.SkillSlug
                        && x.Policy.ActiveMonthsPerXp == policy?.ActiveMonthsPerXp
                    )
                    ?.Xp
                ?? 0;
            if (xp < required)
                throw new GrowthValidationException("growth.experience.threshold-unmet");
        }
    }

    private async Task ConfirmExperienceAsync(
        PerformanceReview row,
        CancellationToken cancellationToken
    )
    {
        var sources = (
            await db
                .ReviewSources.AsNoTracking()
                .Where(x => x.ReviewId == row.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(x => x.Content.Deserialize<ReviewSource>()!)
            .ToArray();
        var policy = row.ExperiencePolicy?.Deserialize<ExperiencePolicy>();
        foreach (var result in CalculateExperience(row, sources))
        {
            var records = sources
                .Where(x => result.SourceIds.Contains(x.Id))
                .SelectMany(x => x.Experience!.Records)
                .GroupBy(x => x.EntryId)
                .Select(x => x.OrderByDescending(r => r.Version).First())
                .ToArray();
            var confirmed = new ConfirmedExperience(
                row.Id,
                result.SkillSlug,
                row.Skills.Single(x => x.SkillSlug == result.SkillSlug).Name,
                row.ClosedAt!.Value,
                policy!,
                result.ActiveMonths,
                result.Xp,
                records
            );
            db.ConfirmedExperience.Add(
                new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    PersonId = row.PersonId,
                    SkillSlug = result.SkillSlug,
                    ConfirmedAt = row.ClosedAt.Value,
                    Content = JsonSerializer.SerializeToDocument(confirmed),
                }
            );
        }
    }
}
