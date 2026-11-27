using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.PlanningAssistance;

/// <summary>Captures only the current author's admitted business sources; no conversation or shared-employee sources are loaded.</summary>
internal sealed class PlanningDraftSources(
    GrowthDbContext db,
    MyRoadmap roadmaps,
    Skills skills,
    TargetProfiles profiles,
    ISkillTags tags,
    RoadmapAuthorization owners,
    FrameworkAuthorization maintainers,
    RoadmapFramework framework,
    IMyAssessmentHistory history,
    IConfirmedSkillLevels standing,
    TimeProvider clock
)
{
    internal async Task AdmitAsync(GrowthDraftTarget target, CancellationToken cancellationToken)
    {
        if (target == null || !Enum.IsDefined(target.Kind))
            throw new GrowthValidationException("growth.planning.target-invalid");
        if (target.Kind is GrowthDraftKind.Skill or GrowthDraftKind.SkillTags)
        {
            if (
                target.RoadmapId != null
                || target.ProfileSlug != null
                || string.IsNullOrWhiteSpace(target.SkillSlug)
            )
                throw new GrowthValidationException("growth.planning.target-invalid");
            await maintainers.EnsureCanMaintainFrameworkAsync(cancellationToken);
            await skills.GetAsync(target.SkillSlug, cancellationToken);
        }
        else if (target.Kind == GrowthDraftKind.JobProfile)
        {
            if (
                target.RoadmapId != null
                || target.SkillSlug != null
                || string.IsNullOrWhiteSpace(target.ProfileSlug)
            )
                throw new GrowthValidationException("growth.planning.target-invalid");
            await maintainers.EnsureCanMaintainFrameworkAsync(cancellationToken);
            await profiles.GetAsync(target.ProfileSlug, cancellationToken);
        }
        else
        {
            if (target.RoadmapId == null || target.SkillSlug != null || target.ProfileSlug != null)
                throw new GrowthValidationException("growth.planning.target-invalid");
            await roadmaps.GetRoadmapAsync(target.RoadmapId.Value, cancellationToken);
        }
    }

    internal async Task<PlanningDraftInput> CaptureAsync(
        GrowthDraftTarget target,
        string instruction,
        IReadOnlyList<ObjectiveRequirement> selected,
        CancellationToken cancellationToken
    )
    {
        await AdmitAsync(target, cancellationToken);
        if (
            selected == null
            || selected.Any(x => x == null)
            || selected.Count > 500
            || selected.Distinct().Count() != selected.Count
        )
            throw new GrowthValidationException("growth.planning.selection-invalid");
        if (
            target.Kind
            is GrowthDraftKind.Skill
                or GrowthDraftKind.SkillTags
                or GrowthDraftKind.JobProfile
        )
        {
            if (selected.Count != 0)
                throw new GrowthValidationException("growth.planning.target-invalid");
            var classification = target.Kind == GrowthDraftKind.SkillTags;
            var jobProfile =
                target.Kind == GrowthDraftKind.JobProfile
                    ? await CaptureProfileAsync(target.ProfileSlug!, cancellationToken)
                    : null;
            var skill = jobProfile is null
                ? await skills.GetAsync(target.SkillSlug!, cancellationToken)
                : null;
            var available =
                classification && skill is not null
                    ? (await tags.ListAsync(cancellationToken))
                        .Where(tag => !skill.TagIds.Contains(tag.Id))
                        .OrderBy(tag => tag.Id)
                        .ToArray()
                    : null;
            return new(
                target,
                instruction,
                Today(),
                null,
                classification && skill is not null ? HideSkillSources(skill) : skill,
                null,
                [],
                [],
                [],
                [],
                [],
                jobProfile,
                available
            );
        }

        if (
            target.RoadmapId == null
            || target.SkillSlug != null
            || target.Kind == GrowthDraftKind.Baseline && selected.Count != 0
            || target.Kind == GrowthDraftKind.Objectives && selected.Count == 0
        )
            throw new GrowthValidationException("growth.planning.target-invalid");
        var person = await owners.RequireSelfAsync(cancellationToken);
        var roadmap = (
            await roadmaps.GetRoadmapAsync(target.RoadmapId.Value, cancellationToken)
        ).Roadmap!;
        var current = await standing.ListAsync(person.Id, cancellationToken);
        TargetProfileRevision? profile = roadmap.Content.TargetProfile is { } reference
            ? await framework.RequireProfileAsync(
                reference.Slug,
                reference.Revision,
                cancellationToken
            )
            : null;
        var references = roadmap
            .Content.Baselines.Select(x => (x.SkillSlug, x.Revision))
            .Concat(profile?.Content.Requirements.Select(x => (x.SkillSlug, x.Revision)) ?? [])
            .Concat(current.Select(x => (x.SkillSlug, x.Revision)))
            .Concat(selected.Select(x => (x.SkillSlug, x.Revision)))
            .ToHashSet();
        // Baseline mapping needs the published vocabulary, including when there is no target yet.
        if (target.Kind == GrowthDraftKind.Baseline)
        {
            for (var page = 0; ; page++)
            {
                var list = await framework.SkillsAsync(new(page, 100), null, cancellationToken);
                foreach (var skill in list.Items)
                    references.Add((skill.Slug, skill.Revision));
                if ((page + 1) * list.PageSize >= list.TotalCount)
                    break;
            }
        }

        var definitions = new List<ObjectiveAssistanceSkill>();
        foreach (
            var item in references
                .OrderBy(x => x.SkillSlug, StringComparer.Ordinal)
                .ThenBy(x => x.Revision)
        )
            definitions.Add(
                new(
                    item.SkillSlug,
                    await framework.RequireSkillAsync(
                        item.SkillSlug,
                        item.Revision,
                        cancellationToken
                    )
                )
            );
        await framework.ValidateRequirementsAsync(selected, cancellationToken);
        var requirements =
            target.Kind == GrowthDraftKind.Objectives
                ? ObjectiveAssistanceSources.Expand(new("", "", "", null, selected), definitions)
                : [];
        var existing =
            target.Kind == GrowthDraftKind.Objectives
                ? await db
                    .RoadmapObjectives.AsNoTracking()
                    .Where(x => x.RoadmapId == roadmap.Id)
                    .OrderBy(x => x.Slug)
                    .ToArrayAsync(cancellationToken)
                : [];
        var assessments = new List<HistoricalAssessmentDetail>();
        if (target.Kind == GrowthDraftKind.Baseline)
        {
            for (var page = 0; ; page++)
            {
                var list = await history.ListAsync(new(page, 100), cancellationToken);
                foreach (
                    var item in list.Items.Where(x => x.State == HistoricalAssessmentState.Recorded)
                )
                {
                    var record = await history.GetAsync(item.Slug, cancellationToken);
                    assessments.Add(
                        record with
                        {
                            Content = record.Content with
                            {
                                SourceText = "",
                                Conclusions = [],
                                ReportedSummaries = [],
                            },
                        }
                    );
                }

                if ((page + 1) * list.PageSize >= list.TotalCount)
                    break;
            }
        }

        return new(
            target,
            instruction,
            Today(),
            roadmap,
            null,
            profile,
            definitions,
            requirements,
            existing
                .Select(x => new PlanningObjective(
                    x.Slug,
                    x.Version,
                    x.State,
                    x.Content.Title,
                    x.Content.Requirements
                ))
                .ToArray(),
            current,
            assessments
        );
    }

    internal static void RequireEditable(PlanningDraftInput input)
    {
        if (
            input.Skill is { } skill
                && (
                    skill.IsArchived
                    || input.Target.Kind == GrowthDraftKind.Skill && skill.Draft == null
                )
            || input.Roadmap is { State: not RoadmapState.Active }
            || input.Profile is { Draft: null }
        )
            throw new GrowthConflictException();
    }

    private async Task<JobProfileDraftContext> CaptureProfileAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var profile = await profiles.GetAsync(slug, cancellationToken);
        var options = await (
            from skill in db.Skills.AsNoTracking()
            join revision in db.SkillRevisions.AsNoTracking().IgnoreAutoIncludes()
                on new { SkillId = skill.Id, Number = skill.PublishedNumber } equals new
                {
                    revision.SkillId,
                    Number = (int?)revision.Number,
                }
            join level in db.SkillLevels.AsNoTracking()
                on new { revision.SkillId, revision.Number } equals new
                {
                    level.SkillId,
                    Number = level.Revision,
                }
            where !skill.IsArchived && revision.IsPublished
            orderby skill.Slug, level.Key
            select new JobProfileSkillLevel(
                skill.Slug,
                revision.Number,
                revision.Name,
                level.Key,
                level.Label
            )
        ).ToArrayAsync(cancellationToken);
        return new(profile.Version, profile.Draft?.Content, options);
    }

    private static SkillDetail HideSkillSources(SkillDetail skill) =>
        skill with
        {
            Draft = WithoutSourceText(skill.Draft),
            Published = WithoutSourceText(skill.Published),
        };

    private static SkillRevision? WithoutSourceText(SkillRevision? revision) =>
        revision is null
            ? null
            : revision with
            {
                Content = revision.Content with { SourceText = "" },
            };

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
}
