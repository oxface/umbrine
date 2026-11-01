using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>Retains exactly the authorized criterion revisions observed by one private conversation.</summary>
/// <remarks>Observations support proposal admission; Apply still locks and rechecks current database versions.</remarks>
internal sealed class ObservedCriterionReferences(IEnumerable<CriterionCatalogueEntry> entries)
{
    private readonly Dictionary<string, CriterionCatalogueEntry> observed = entries.ToDictionary(
        x => $"{x.Slug}/{x.Revision.Number}"
    );

    internal CriterionRevision GetObservedRevision(string slug, int revision) =>
        observed[$"{slug}/{revision}"].Revision;

    internal IList<CriterionCatalogueEntry> Entries => observed.Values.ToList();

    internal void Record(CriterionCatalogueEntry entry) =>
        observed[$"{entry.Slug}/{entry.Revision.Number}"] = entry;

    internal void ValidateObservedReferences(IEnumerable<CriterionSuggestion> suggestions)
    {
        var items = suggestions.ToArray();
        ValidateObservedSelections(items);
        foreach (var item in items.Where(x => x.Action == CriterionSuggestionAction.Revise))
            CriterionDraftRules.Validate(
                item.Content!,
                GetObservedRevision(item.CriterionSlug!, item.Revision!.Value)
                    .Content.Levels.Select(x => new RatingScaleLevel(x.Key, x.Label))
                    .ToArray()
            );
    }

    internal void ValidateObservedSelections(IEnumerable<CriterionSuggestion> suggestions)
    {
        foreach (var item in suggestions.Where(x => x.Action != CriterionSuggestionAction.Create))
        {
            if (
                !observed.TryGetValue($"{item.CriterionSlug}/{item.Revision}", out var source)
                || source.Version != item.ExpectedVersion
                || item.Action == CriterionSuggestionAction.Reuse
                    && item.ChangeIntent is not null
                    && (
                        item.ChangeIntent != CriterionChangeIntent.Reconcile
                        || !source.HasDraft
                        || source.Revision.IsPublished
                    )
                || item.Action == CriterionSuggestionAction.Revise
                    && (
                        source.Revision.IsPublished
                            ? source.HasDraft
                                || source.Revision.Number != source.LatestPublishedRevision
                            : !source.HasDraft || item.ChangeIntent != CriterionChangeIntent.Extend
                    )
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
        }
    }
}
