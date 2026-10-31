using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

/// <summary>Retains exactly the authorized criterion revisions observed by one private conversation.</summary>
/// <remarks>Observations support proposal admission; Apply still locks and rechecks current database versions.</remarks>
internal sealed class ObservedCriterionReferences(string serializedReferences)
{
    private readonly Dictionary<string, CriterionCatalogueEntry> observed =
        JsonSerializer.Deserialize<Dictionary<string, CriterionCatalogueEntry>>(
            serializedReferences
        ) ?? [];

    internal string Serialize() => JsonSerializer.Serialize(observed);

    internal void Record(CriterionCatalogueEntry entry) =>
        observed[$"{entry.Slug}/{entry.Revision.Number}"] = entry;

    internal void ValidateObservedReferences(OpeningTypeProposal proposal)
    {
        foreach (
            var item in proposal.Criteria.Where(x => x.Action != CriterionSuggestionAction.Create)
        )
        {
            if (
                !observed.TryGetValue($"{item.CriterionSlug}/{item.Revision}", out var source)
                || source.Version != item.ExpectedVersion
                || item.Action == CriterionSuggestionAction.Revise
                    && (
                        source.HasDraft
                        || !source.Revision.IsPublished
                        || source.Revision.Number != source.LatestPublishedRevision
                    )
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
            if (item.Action == CriterionSuggestionAction.Revise)
                CriterionDraftRules.Validate(
                    item.Content!,
                    source
                        .Revision.Content.Levels.Select(x => new RatingScaleLevel(x.Key, x.Label))
                        .ToArray()
                );
        }
    }
}
