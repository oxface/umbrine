using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Experience;

namespace Umbrine.Growth.PerformanceReviews.Assistance;

/// <summary>Builds coverage context solely from an already admitted review and its official experience totals.</summary>
public static class ReviewCoverageSources
{
    public static bool IsCoverage(ReviewAssistanceKind kind) =>
        kind is ReviewAssistanceKind.SelfCoverage or ReviewAssistanceKind.ConsolidationCoverage;

    public static ReviewCoverageContext Capture(
        ReviewAssistanceKind kind,
        Guid? participantId,
        PerformanceReviewDetail review
    )
    {
        var requirements = review
            .Skills.SelectMany(scope =>
                scope.PointKeys.Count == 0
                    ? CoverageRules.Expand(
                        scope.SkillSlug,
                        scope.Revision,
                        scope.Rubric,
                        scope.TargetLevelKey
                    )
                    : scope.Rubric.Levels.SelectMany(level =>
                        level
                            .Points.Where(point => scope.PointKeys.Contains(point.Key))
                            .SelectMany(point =>
                                CoverageRules.Expand(
                                    scope.SkillSlug,
                                    scope.Revision,
                                    scope.Rubric,
                                    level.Key,
                                    point.Key
                                )
                            )
                    )
            )
            .DistinctBy(x => x.Key)
            .ToArray();
        var material = new List<ReviewCoverageMaterial>();
        void Add(string key, string skill, string label, string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
                material.Add(new(key, skill, label, text));
        }

        void Assessment(
            string key,
            string author,
            ReviewContributionContent content,
            IReadOnlyList<ReviewSkillScope> scope
        )
        {
            Add(key + ":overall", "", author + " · Overall conclusion", content.OverallConclusion);
            foreach (
                var finding in content.Skills.Where(finding =>
                    scope.Any(item => item.SkillSlug == finding.SkillSlug)
                )
            )
            {
                Add(
                    key + ":" + finding.SkillSlug,
                    finding.SkillSlug,
                    author + " · Assessment",
                    $"{finding.Outcome}; level {finding.LevelKey ?? "none"}; basis {finding.Basis}; current-standing decision {finding.LevelDecision}; rubric revision {scope.Single(x => x.SkillSlug == finding.SkillSlug).Revision}.\n{finding.Narrative}\n{finding.DeferralReason}"
                );
                if (finding.AssessedPointKeys.Count > 0)
                    Add(
                        key + ":" + finding.SkillSlug + ":points",
                        finding.SkillSlug,
                        author + " · Human-selected requirements",
                        string.Join(", ", finding.AssessedPointKeys)
                    );
            }
        }

        if (kind == ReviewAssistanceKind.SelfCoverage)
        {
            var own = review
                .Contributions.Where(x => x.ParticipantId == participantId)
                .OrderBy(x => x.SubmittedAt is not null)
                .ThenByDescending(x => x.Version)
                .FirstOrDefault();
            if (own is not null)
                Assessment("self", "Self-assessment", own.Content, own.Scope);
        }
        else
        {
            if (review.Consolidation is { } consolidation)
                Assessment(
                    "result",
                    "Proposed consolidation",
                    consolidation.Content,
                    review.Skills
                );
            foreach (
                var contribution in review
                    .Contributions.Where(x =>
                        x.SubmittedAt is not null
                        && review.Participants.Any(participant =>
                            participant.Id == x.ParticipantId
                            && participant.IsActive
                            && participant.Submitted
                            && !participant.NeedsRevision
                        )
                    )
                    .GroupBy(x => x.ParticipantId)
                    .Select(group => group.OrderByDescending(x => x.Version).First())
            )
                Assessment(
                    $"submission:{contribution.ParticipantId:D}:{contribution.Version}",
                    review.Participants.Single(x => x.Id == contribution.ParticipantId).Person.Name
                        + $" · {contribution.SubmittedAt:yyyy-MM-dd}",
                    contribution.Content,
                    contribution.Scope
                );
        }

        var experienceVersions = review
            .Sources.Where(x => x.Kind == "experience" && x.Experience is not null)
            .GroupBy(x => (x.ScopeKey, x.SkillSlug))
            .ToDictionary(
                group => group.Key,
                group => group.Max(x => x.Experience!.Records.Max(record => record.Version))
            );
        foreach (
            var source in review.Sources.Where(x =>
                x.Kind != "experience"
                || x.Experience is null
                || x.Experience.Records.Max(record => record.Version)
                    == experienceVersions[(x.ScopeKey, x.SkillSlug)]
            )
        )
        {
            Add(
                $"source:{source.Id:D}",
                source.SkillSlug,
                source.Title
                    + " · "
                    + source.Kind
                    + $" · rubric revision {source.Revision} · "
                    + source.Author
                    + $" · {source.AssessedAt:yyyy-MM-dd}",
                source.Description
            );
            foreach (var progress in source.Evidence)
            {
                Add(
                    $"source:{source.Id:D}:{progress.Key}:notes",
                    source.SkillSlug,
                    source.Title + " · Saved notes",
                    progress.Notes
                );
                for (var index = 0; index < progress.Evidence.Count; index++)
                {
                    var item = progress.Evidence[index];
                    Add(
                        $"source:{source.Id:D}:{progress.Key}:{index}",
                        source.SkillSlug,
                        source.Title + " · " + item.Label,
                        item.SuppliedText
                            + (item.Url is null ? "" : "\nUnfetched URL reference: " + item.Url)
                    );
                }
            }
        }

        var xp = review
            .Skills.Select(scope =>
            {
                var required = requirements
                    .Where(x => x.Reference?.SkillSlug == scope.SkillSlug)
                    .SelectMany(x =>
                        scope
                            .Rubric.Levels.SelectMany(l => l.Points)
                            .Where(p => p.Key == x.Reference!.PointKey)
                    )
                    .Select(x => x.RequiredXp ?? 0)
                    .DefaultIfEmpty(0)
                    .Max();
                var records = review
                    .Sources.Where(x => x.SkillSlug == scope.SkillSlug && x.Experience is not null)
                    .SelectMany(x => x.Experience!.Records);
                var claimed = ExperienceMath.Calculate(
                    scope.SkillSlug,
                    scope.Name,
                    records,
                    review.ExperiencePolicy
                );
                var prior = review
                    .Sources.Where(x =>
                        x.Kind == "confirmed-experience" && x.SkillSlug == scope.SkillSlug
                    )
                    .OrderByDescending(x => x.AssessedAt)
                    .FirstOrDefault()
                    ?.Experience;
                return new ReviewCoverageExperience(
                    scope.SkillSlug,
                    scope.Name,
                    required,
                    claimed.Xp,
                    kind == ReviewAssistanceKind.ConsolidationCoverage
                        ? review
                            .ExperienceResults?.SingleOrDefault(x => x.SkillSlug == scope.SkillSlug)
                            ?.Xp
                        : null,
                    prior?.ConfirmedXp,
                    review.ExperiencePolicy?.ActiveMonthsPerXp,
                    prior?.ActiveMonthsPerXp,
                    kind == ReviewAssistanceKind.ConsolidationCoverage
                        ? review
                            .ExperienceResults?.SingleOrDefault(x => x.SkillSlug == scope.SkillSlug)
                            ?.SourceIds
                        : null
                );
            })
            .ToArray();
        return new(
            kind,
            requirements,
            material.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray(),
            xp
        );
    }

    public static void Validate(ReviewCoverageProposal proposal, ReviewCoverageContext input)
    {
        if (
            proposal is null
            || string.IsNullOrWhiteSpace(proposal.Summary)
            || proposal.Summary.Length > 16000
            || proposal.Items is null
            || proposal.Citations is null
        )
            throw new InvalidOperationException("Missing coverage report.");
        var material = input.Material.ToDictionary(x => x.Key, StringComparer.Ordinal);
        CoverageRules.Validate(
            proposal.Items,
            input.Requirements.Select(x => x.Key).ToArray(),
            material.Keys.ToHashSet(StringComparer.Ordinal)
        );
        if (
            proposal.Citations.Count > 2000
            || proposal.Citations.Any(c =>
                !material.TryGetValue(c.EvidenceKey, out var source)
                || string.IsNullOrWhiteSpace(c.Quote)
                || c.Quote.Length > 4000
                || !source.Text.Contains(c.Quote, StringComparison.Ordinal)
            )
            || proposal
                .Items.SelectMany(x => x.EvidenceKeys)
                .Any(key => !proposal.Citations.Any(c => c.EvidenceKey == key))
        )
            throw new InvalidOperationException("Unobserved coverage quotation.");
        foreach (var item in proposal.Items)
        {
            var skill = input
                .Requirements.Single(x => x.Key == item.RequirementKey)
                .Reference?.SkillSlug;
            if (
                item.EvidenceKeys.Any(key =>
                    material[key].SkillSlug.Length > 0 && material[key].SkillSlug != skill
                )
            )
                throw new InvalidOperationException("A citation belongs to another skill.");
        }
    }
}
