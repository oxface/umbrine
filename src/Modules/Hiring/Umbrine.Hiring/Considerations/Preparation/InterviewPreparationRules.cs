using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Considerations.Preparation;

/// <summary>Private eligibility context; exclusion owners are never part of the public material projection.</summary>
internal sealed record PreparationMaterialSource(
    PreparationMaterial Material,
    IReadOnlyDictionary<string, int> CriterionRevisions,
    bool IsActive,
    bool IsLatest,
    IReadOnlySet<Guid> ExcludedPersonIds
)
{
    internal InterviewContentDraft Content { get; init; } =
        new(InterviewContentKind.Question, new("", "", "", "", "", ""), []);
}

internal static class InterviewPreparationRules
{
    internal static void Validate(IReadOnlyList<InterviewSectionSelection> sections)
    {
        if (
            sections is null
            || sections.Count > 100
            || sections.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.SectionKey)
                || x.SectionKey.Length > 100
                || x.ParticipantIds is null
                || x.Materials is null
                || x.ParticipantIds.Count > 50
                || x.Materials.Count > 100
                || x.DeliveryNotes is null
                || x.DeliveryNotes.Length > 8000
                || x.ParticipantIds.Any(id => id == Guid.Empty)
                || x.ParticipantIds.Distinct().Count() != x.ParticipantIds.Count
                || x.Materials.Any(m =>
                    m is null
                    || string.IsNullOrWhiteSpace(m.Slug)
                    || m.Slug.Length > 100
                    || m.Revision < 1
                    || m.Rationale is null
                    || m.Rationale.Length > 4000
                    || m.DiscussionGuide?.Length > 8000
                    || m.PlannedMinutes is < 1 or > 1440
                    || !x.ParticipantIds.Contains(m.PersonId)
                )
                || x.Materials.Select(m => m.Slug).Distinct().Count() != x.Materials.Count
            )
            || sections.Select(x => x.SectionKey).Distinct().Count() != sections.Count
        )
            throw new HiringValidationException("hiring.preparation.invalid");
    }

    internal static void ValidateUsage(PreparedMaterial selection, PreparationMaterial source)
    {
        if (
            selection.PlannedMinutes is { } planned
            && source.EstimatedMinutes is { } original
            && planned < original
            && string.IsNullOrWhiteSpace(selection.DiscussionGuide)
        )
            throw new HiringValidationException("hiring.preparation.usage-guide-required");
    }

    internal static bool IsEligible(
        PreparationMaterialSource source,
        OpeningBlueprintSection section,
        Guid personId,
        OpeningInterviewerPoolDetail pool
    ) =>
        source.IsActive
        && !source.ExcludedPersonIds.Contains(personId)
        && pool.Members.Any(x => x.PersonId == personId && x.IsActive)
        && section.CriterionSlugs.Any(slug => HasQualifiedCoverage(source, slug, personId, pool));

    private static bool HasQualifiedCoverage(
        PreparationMaterialSource source,
        string criterionSlug,
        Guid personId,
        OpeningInterviewerPoolDetail pool
    ) =>
        pool.Coverage.Any(x =>
            x.CriterionSlug == criterionSlug
            && source.CriterionRevisions.TryGetValue(x.CriterionSlug, out var revision)
            && revision == x.Revision
            && x.InterviewerIds.Contains(personId)
        );

    internal static IReadOnlyList<InterviewSectionFeasibility> Analyze(
        IReadOnlyList<PreparedInterviewSection> sections,
        OpeningInterviewerPoolDetail pool,
        IReadOnlyList<PreparationMaterialSource> material
    )
    {
        // A library item reused in several sections is one piece of preparation, not extra time.
        var counted = new HashSet<string>(StringComparer.Ordinal);
        return sections
            .Select(prepared =>
            {
                var section = prepared.Section;
                var selection = prepared.Selection;
                var warnings = new HashSet<string>(StringComparer.Ordinal);
                var participants = selection.ParticipantIds;
                if (participants.Count == 0)
                    warnings.Add("participants-missing");
                if (participants.Any(id => !pool.Members.Any(x => x.PersonId == id && x.IsActive)))
                    warnings.Add("participant-unavailable");
                if (
                    section.CriterionSlugs.Any(slug =>
                        !pool.Coverage.Any(x =>
                            x.CriterionSlug == slug
                            && x.InterviewerIds.Intersect(participants).Any()
                        )
                    )
                )
                    warnings.Add("qualification-gap");
                var available = material
                    .Where(x =>
                        x.IsLatest && participants.Any(id => IsEligible(x, section, id, pool))
                    )
                    .DistinctBy(x => x.Material.Slug)
                    .ToArray();
                if (
                    section.CriterionSlugs.Count > 0
                    && section.Minutes is { } budget
                    && available.Sum(x => x.Material.EstimatedMinutes ?? 0) < budget
                )
                    warnings.Add("available-shortfall");
                if (available.Any(x => x.Material.EstimatedMinutes is null))
                    warnings.Add("available-duration-unknown");
                var selected =
                    new List<(PreparationMaterialSource Source, PreparedMaterial Usage)>();
                var covered = new HashSet<string>(StringComparer.Ordinal);
                foreach (var item in selection.Materials)
                {
                    var source = material.SingleOrDefault(x =>
                        x.Material.Slug == item.Slug && x.Material.Revision == item.Revision
                    );
                    if (source is null || !IsEligible(source, section, item.PersonId, pool))
                        warnings.Add("material-unavailable");
                    if (item.IsBackup)
                        continue;
                    if (!counted.Add(item.Slug))
                        warnings.Add("duplicate-material");
                    else if (source is not null)
                    {
                        selected.Add((source, item));
                        if (
                            participants.Contains(item.PersonId)
                            && IsEligible(source, section, item.PersonId, pool)
                        )
                            covered.UnionWith(
                                section.CriterionSlugs.Where(slug =>
                                    HasQualifiedCoverage(source, slug, item.PersonId, pool)
                                )
                            );
                    }
                }

                if (section.CriterionSlugs.Any(slug => !covered.Contains(slug)))
                    warnings.Add("material-coverage-gap");
                var known = selected.Sum(x =>
                    x.Usage.PlannedMinutes ?? x.Source.Material.EstimatedMinutes ?? 0
                );
                var unknown = selected.Count(x =>
                    x.Usage.PlannedMinutes is null && x.Source.Material.EstimatedMinutes is null
                );
                if (unknown > 0)
                    warnings.Add("selected-duration-unknown");
                if (section.CriterionSlugs.Count > 0 && section.Minutes is { } minutes)
                {
                    if (known > minutes)
                        warnings.Add("selected-over-budget");
                }

                return new InterviewSectionFeasibility(
                    section.Key,
                    available.Sum(x => x.Material.EstimatedMinutes ?? 0),
                    available.Count(x => x.Material.EstimatedMinutes is null),
                    known,
                    unknown,
                    warnings.ToArray(),
                    section.CriterionSlugs.Where(covered.Contains).ToArray()
                );
            })
            .ToArray();
    }
}
