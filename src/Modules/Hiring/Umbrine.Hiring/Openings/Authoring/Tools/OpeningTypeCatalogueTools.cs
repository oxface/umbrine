using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Openings.Authoring.Tools;

/// <summary>Read-only native tools for choosing an existing Opening type revision.</summary>
internal sealed class OpeningTypeCatalogueTools(
    IOpeningTypesService types,
    OpeningScopeReferences references
)
{
    internal IList<AITool> CreateTools() =>
        [
            AIFunctionFactory.Create(
                SearchOpeningTypesAsync,
                "SearchOpeningTypes",
                "Search authorized Opening types, 25 per page. Use an empty query to browse."
            ),
            AIFunctionFactory.Create(
                ReadOpeningTypeAsync,
                "ReadOpeningType",
                "Read an exact Opening type revision including its criteria. Revision 0 selects its current draft, otherwise latest published revision."
            ),
        ];

    private Task<PagedResult<OpeningTypeSummary>> SearchOpeningTypesAsync(
        string query,
        int pageIndex = 0,
        CancellationToken cancellationToken = default
    ) => types.ListAsync(new(pageIndex, 25), query, null, "name", false, cancellationToken);

    private async Task<OpeningTypeCatalogueEntry> ReadOpeningTypeAsync(
        string slug,
        int revision = 0,
        CancellationToken cancellationToken = default
    )
    {
        var detail = await types.GetAsync(slug, cancellationToken);
        var number =
            revision > 0
                ? revision
                : (detail.Draft ?? detail.Published ?? throw new HiringConflictException()).Number;
        var content = await types.GetRevisionAsync(slug, number, cancellationToken);
        var entry = new OpeningTypeCatalogueEntry(
            slug,
            detail.Version,
            content with
            {
                Content = content.Content with { BackgroundNotes = "" },
            }
        );
        references.Record(entry);
        return entry;
    }
}
