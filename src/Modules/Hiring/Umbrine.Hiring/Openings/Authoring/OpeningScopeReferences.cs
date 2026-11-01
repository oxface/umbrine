using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;

namespace Umbrine.Hiring.Openings.Authoring;

/// <summary>Retains authorized, exact catalogue observations for a private Opening conversation.</summary>
/// <remarks>Admission is not authorization. Apply must recheck locked sources and their current versions.</remarks>
internal sealed class OpeningScopeReferences(
    IEnumerable<CriterionCatalogueEntry> criteria,
    IEnumerable<OpeningTypeCatalogueEntry> openingTypes
)
{
    internal ObservedCriterionReferences Criteria { get; } = new(criteria);
    private readonly Dictionary<string, OpeningTypeCatalogueEntry> types =
        openingTypes.ToDictionary(x => $"{x.Slug}/{x.Revision.Number}");

    internal IList<OpeningTypeCatalogueEntry> Types => types.Values.ToList();

    internal void Record(OpeningTypeCatalogueEntry entry) =>
        types[$"{entry.Slug}/{entry.Revision.Number}"] = entry;

    internal OpeningTypeCatalogueEntry GetType(OpeningTypeSuggestion selection)
    {
        if (
            !types.TryGetValue($"{selection.Slug}/{selection.Revision}", out var entry)
            || entry.Version != selection.ExpectedVersion
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
        return entry;
    }

    internal OpeningSource ResolveProposalSource(OpeningScopeProposal scope)
    {
        if (
            scope.AdditionalCriteria is null
            || scope.AdditionalCriteria.Any(x => x is null || x.Criterion is null)
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
        Criteria.ValidateObservedReferences(
            scope.AdditionalCriteria.Select(x => x.Criterion).ToArray()
        );
        var type = scope.OpeningType is null ? null : GetType(scope.OpeningType).Revision;
        var criteria =
            type?.Criteria.Select(x => new OpeningCriterionSource(
                    x.CriterionSlug,
                    x.Revision,
                    true,
                    x.IsPublished,
                    x.Content
                ))
                .ToList()
            ?? [];
        foreach (var additional in scope.AdditionalCriteria)
        {
            var item = additional.Criterion;
            if (item.Action == CriterionSuggestionAction.Create)
                continue;
            if (criteria.Any(x => x.CriterionSlug == item.CriterionSlug))
                throw new InferenceException(InferenceFailure.InvalidOutput);
            var revision = Criteria.GetObservedRevision(item.CriterionSlug!, item.Revision!.Value);
            criteria.Add(
                new(
                    item.CriterionSlug!,
                    revision.Number,
                    false,
                    revision.IsPublished,
                    revision.Content
                )
            );
        }

        if (
            criteria.Count
                + scope.AdditionalCriteria.Count(x =>
                    x.Criterion.Action == CriterionSuggestionAction.Create
                )
            > 100
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
        return new(type?.Content.Name, type?.Number, type?.IsPublished ?? false, criteria);
    }
}
