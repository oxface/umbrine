using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Openings.Authoring;

namespace Umbrine.InferenceEvals.Hiring.Openings;

// Deterministic read-only catalogue for live generation; production admission still validates output.
public sealed record OpeningEvaluationCatalogue(
    OpeningTypeCatalogueEntry[] Types,
    CriterionCatalogueEntry[] Criteria
)
{
    public IList<AITool> CreateTools() =>
        [
            AIFunctionFactory.Create(
                (string query, int pageIndex = 0) =>
                {
                    var matches = Types
                        .Where(x =>
                            x.Revision.Content.Name.Contains(
                                query,
                                StringComparison.OrdinalIgnoreCase
                            )
                        )
                        .ToArray();
                    return new PagedResult<OpeningTypeSummary>(
                        matches
                            .Skip(pageIndex * 25)
                            .Take(25)
                            .Select(x => new OpeningTypeSummary(
                                x.Slug,
                                x.Revision.Content.Name,
                                !x.Revision.IsPublished,
                                x.Revision.IsPublished ? x.Revision.Number : null
                            ))
                            .ToArray(),
                        pageIndex,
                        25,
                        matches.Length
                    );
                },
                "SearchOpeningTypes",
                "Search Opening type names, 25 per page; empty query browses."
            ),
            AIFunctionFactory.Create(
                (string slug, int revision = 0) =>
                    Types.Single(x =>
                        x.Slug == slug && (revision == 0 || revision == x.Revision.Number)
                    ),
                "ReadOpeningType",
                "Read exact type revision, 0 chooses current."
            ),
            AIFunctionFactory.Create(
                (string query, int pageIndex = 0) =>
                {
                    var matches = Criteria
                        .Where(x =>
                            x.Revision.Content.Name.Contains(
                                query,
                                StringComparison.OrdinalIgnoreCase
                            )
                        )
                        .ToArray();
                    return new PagedResult<CriterionSummary>(
                        matches
                            .Skip(pageIndex * 25)
                            .Take(25)
                            .Select(x => new CriterionSummary(
                                x.Slug,
                                x.Revision.Content.Name,
                                x.HasDraft,
                                x.LatestPublishedRevision
                            ))
                            .ToArray(),
                        pageIndex,
                        25,
                        matches.Length
                    );
                },
                "SearchCriteria",
                "Search criterion names, 25 per page; empty query browses."
            ),
            AIFunctionFactory.Create(
                (string slug, int revision = 0) =>
                    Criteria.Single(x =>
                        x.Slug == slug && (revision == 0 || revision == x.Revision.Number)
                    ),
                "ReadCriterion",
                "Read exact criterion revision, 0 chooses current."
            ),
        ];

    public OpeningSource ResolveScope(OpeningScopeProposal scope)
    {
        var references = new OpeningScopeReferences([], []);
        foreach (var entry in Types)
            references.Record(entry);
        foreach (var entry in Criteria)
            references.Criteria.Record(entry);
        return references.ResolveProposalSource(scope);
    }
}
