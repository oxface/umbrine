using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings;

/// <summary>Resolves explicitly selected revisions without copying or changing reusable definitions.</summary>
internal sealed class OpeningSources(
    HiringDefinitionLocks definitionLocks,
    IOpeningTypesService types,
    ICriteriaService criteria
)
{
    internal async Task<OpeningSource> ResolveAsync(
        OpeningDraft draft,
        CancellationToken cancellationToken
    )
    {
        OpeningTypeRevision? type = draft.OpeningType is { } selection
            ? await types.GetRevisionAsync(selection.Slug, selection.Revision, cancellationToken)
            : null;
        var sources = await ApplyRevisionOverridesAsync(
            type?.Criteria.Select(x => new OpeningCriterionSource(
                x.CriterionSlug,
                x.Revision,
                true,
                x.IsPublished,
                x.Content
            )) ?? [],
            draft.Requirements,
            cancellationToken
        );

        foreach (var reference in draft.AdditionalCriteria)
        {
            // Inherited selection wins when a later type change also includes an additional criterion.
            if (sources.Any(x => x.CriterionSlug == reference.CriterionSlug))
                continue;
            var revision = await criteria.GetRevisionAsync(
                reference.CriterionSlug,
                reference.Revision,
                cancellationToken
            );
            sources.Add(
                new(
                    reference.CriterionSlug,
                    reference.Revision,
                    false,
                    revision.IsPublished,
                    revision.Content
                )
            );
        }

        if (sources.Count > 100)
            throw new HiringValidationException("hiring.opening.invalid");
        return new(type?.Content.Name, type?.Number, type?.IsPublished ?? false, sources);
    }

    /// <summary>Resolves the effective rubric of a proposed scope: its observed type revision with this
    /// Opening's saved inherited-criterion revision selections, plus its observed additional criteria.</summary>
    /// <remarks>Selections resolve exactly as a saved draft's do, so validation, review and adoption use the rubric
    /// that Apply keeps. Observations are not authorization; Apply must lock its sources and compare again.</remarks>
    internal async Task<OpeningSource> ResolveProposalAsync(
        OpeningScopeReferences references,
        OpeningScopeProposal scope,
        IEnumerable<OpeningRequirementDraft> requirements,
        CancellationToken cancellationToken
    )
    {
        var observed = references.ResolveProposalSource(scope);
        var inherited = await ApplyRevisionOverridesAsync(
            observed.Criteria.Where(x => x.IsInherited),
            requirements,
            cancellationToken
        );

        return observed with
        {
            Criteria = [.. inherited, .. observed.Criteria.Where(x => !x.IsInherited)],
        };
    }

    /// <summary>Locks selected source aggregates until the caller's transaction ends, preventing source changes during adoption.</summary>
    internal async Task LockAsync(
        IReadOnlyList<OpeningDraft> drafts,
        CancellationToken cancellationToken
    )
    {
        await definitionLocks.LockOpeningTypesForReadAsync(
            drafts.Where(x => x.OpeningType is not null).Select(x => x.OpeningType!.Slug),
            cancellationToken
        );

        var criterionSlugs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var draft in drafts)
        foreach (var criterion in (await ResolveAsync(draft, cancellationToken)).Criteria)
            criterionSlugs.Add(criterion.CriterionSlug);

        await definitionLocks.LockCriteriaForReadAsync(criterionSlugs, cancellationToken);
    }

    internal static string Version(OpeningSource source) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(source)));

    /// <summary>Replaces each inherited criterion's type revision with this Opening's saved selection, if any.</summary>
    private async Task<List<OpeningCriterionSource>> ApplyRevisionOverridesAsync(
        IEnumerable<OpeningCriterionSource> inherited,
        IEnumerable<OpeningRequirementDraft> requirements,
        CancellationToken cancellationToken
    )
    {
        var sources = new List<OpeningCriterionSource>();
        foreach (var criterion in inherited)
        {
            var revisionOverride = requirements
                .SingleOrDefault(x => x.CriterionSlug == criterion.CriterionSlug)
                ?.RevisionOverride;
            if (revisionOverride is not { } number)
            {
                sources.Add(criterion);
                continue;
            }

            var revision = await criteria.GetRevisionAsync(
                criterion.CriterionSlug,
                number,
                cancellationToken
            );
            sources.Add(
                criterion with
                {
                    Revision = revision.Number,
                    IsPublished = revision.IsPublished,
                    Content = revision.Content,
                }
            );
        }

        return sources;
    }
}
