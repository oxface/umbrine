using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes.Authoring.Tools;

/// <summary>Adapts authorized criterion queries into read-only native tools for Opening type drafting.</summary>
internal sealed class OpeningTypeCriterionTools(
    ICriteriaService criteria,
    ObservedCriterionReferences references
)
{
    internal IList<AITool> CreateTools() =>
        [
            AIFunctionFactory.Create(
                SearchCriteriaAsync,
                "SearchCriteria",
                "Search authorized criterion names, returning a page of 25 matches and total count."
            ),
            AIFunctionFactory.Create(
                ReadCriterionAsync,
                "ReadCriterion",
                "Read one exact authorized criterion revision and version. Revision 0 chooses its current draft, otherwise latest published revision."
            ),
        ];

    private Task<PagedResult<CriterionSummary>> SearchCriteriaAsync(
        string query,
        int pageIndex = 0,
        CancellationToken cancellationToken = default
    ) => criteria.ListAsync(new(pageIndex, 25), query, null, "name", false, cancellationToken);

    private async Task<CriterionCatalogueEntry> ReadCriterionAsync(
        string slug,
        int revision = 0,
        CancellationToken cancellationToken = default
    )
    {
        var detail = await criteria.GetAsync(slug, cancellationToken);
        var number =
            revision > 0
                ? revision
                : (detail.Draft ?? detail.Published ?? throw new HiringConflictException()).Number;
        var content = await criteria.GetRevisionAsync(slug, number, cancellationToken);
        // Context is not needed to select or reconcile rubric content. Private chat is never read.
        var entry = new CriterionCatalogueEntry(
            slug,
            detail.Version,
            detail.Draft is not null,
            content with
            {
                Context = "",
            },
            detail.Published?.Number
        );
        references.Record(entry);
        return entry;
    }
}
