using System.Collections.Concurrent;
using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Considerations.Preparation.Authoring.Tools;

/// <summary>Read-only native retrieval over an authorized, source-bound catalogue. Keeps library prose out of the initial prompt.</summary>
/// <remarks>Contains positive eligibility only, never personal exclusion ownership/reasons or private authoring context.</remarks>
public sealed class PreparationCatalogueTools(IReadOnlyList<PreparationCatalogueItem> items)
{
    private readonly ConcurrentDictionary<(string Slug, int Revision), byte> read = new();
    public IReadOnlyList<PreparationCatalogueItem> Items { get; } =
        Array.AsReadOnly(items.ToArray());

    public IList<AITool> CreateTools() =>
        [
            AIFunctionFactory.Create(
                SearchMaterials,
                "SearchPreparationMaterials",
                "Search published eligible material for a section and participant, 10 per page. Empty query browses all candidates and reports known available minutes/unknown durations. No library writes."
            ),
            AIFunctionFactory.Create(
                ReadMaterial,
                "ReadPreparationMaterial",
                "Read exact published material text, follow-ups, level guidance and positive eligibility. Read every selected item before proposing it. No private notes or exclusion reasons."
            ),
        ];

    public PreparationMaterialPage SearchMaterials(
        string sectionKey,
        Guid personId,
        string query = "",
        int pageIndex = 0
    )
    {
        var rows = Items
            .Where(x =>
                x.EligibleFor.Any(e => e.SectionKey == sectionKey && e.PersonIds.Contains(personId))
            )
            .Select(x => x.Material)
            .Where(x =>
                string.IsNullOrWhiteSpace(query)
                || (x.Name + " " + x.TechnologyContext).Contains(
                    query.Trim(),
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Slug, StringComparer.Ordinal)
            .ToArray();
        var page = new PageRequest(pageIndex, 10);
        return new(
            new(rows.Skip(page.Offset).Take(page.PageSize).ToArray(), pageIndex, 10, rows.Length),
            rows.Sum(x => x.EstimatedMinutes ?? 0),
            rows.Count(x => x.EstimatedMinutes is null)
        );
    }

    public PreparationCatalogueItem ReadMaterial(string slug, int revision)
    {
        var item =
            Items.SingleOrDefault(x => x.Material.Slug == slug && x.Material.Revision == revision)
            ?? throw new HiringValidationException("hiring.preparation.material-unavailable");
        read.TryAdd((slug, revision), 0);
        return item;
    }

    internal bool WasRead(PreparedMaterial material) =>
        read.ContainsKey((material.Slug, material.Revision));
}
