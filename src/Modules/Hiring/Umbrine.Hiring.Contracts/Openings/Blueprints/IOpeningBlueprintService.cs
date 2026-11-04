using System.Text.Json;
using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Openings.Blueprints;

/// <summary>One ordered assessment/structural section. Responsibility describes a participant role, never a permission role or named person.</summary>
public sealed record OpeningBlueprintSection(
    string Key,
    string Title,
    string Objective,
    string Responsibility,
    int? Minutes,
    IReadOnlyList<string> CriterionSlugs
)
{
    private readonly List<string> criterionSlugs = CriterionSlugs is null
        ? null!
        : CriterionSlugs.ToList();

    private OpeningBlueprintSection()
        : this("", "", "", "", null, []) { }

    public IReadOnlyList<string> CriterionSlugs
    {
        get => criterionSlugs?.AsReadOnly()!;
        init => criterionSlugs = value is null ? null! : value.ToList();
    }
}

public sealed record OpeningBlueprintContent(
    string Name,
    string Description,
    int? TotalMinutes,
    IReadOnlyList<OpeningBlueprintSection> Sections
)
{
    private readonly List<OpeningBlueprintSection> sections = Sections is null
        ? null!
        : Sections.ToList();

    private OpeningBlueprintContent()
        : this("", "", null, []) { }

    public IReadOnlyList<OpeningBlueprintSection> Sections
    {
        get => sections?.AsReadOnly()!;
        init => sections = value is null ? null! : value.ToList();
    }
}

public sealed record OpeningBlueprintWarning(
    string Code,
    string? SectionKey = null,
    string? CriterionSlug = null
);

public sealed record OpeningBlueprintTiming(
    string SectionKey,
    int? StartsAtMinute,
    int? EndsAtMinute,
    bool IsHandoff
);

public sealed record OpeningBlueprintAnalysis(
    int AllocatedMinutes,
    int UnknownSections,
    int? RemainingMinutes,
    IReadOnlyList<OpeningBlueprintTiming> Timeline,
    IReadOnlyList<OpeningBlueprintWarning> Warnings
);

public sealed record OpeningBlueprintDetail(
    string OpeningSlug,
    long Version,
    OpeningBlueprintContent Content,
    string Context,
    string SourceVersion,
    bool IsSourceChanged,
    OpeningBlueprintAnalysis Analysis,
    OpeningDetail Opening
);

public sealed record SaveOpeningBlueprint(
    OpeningBlueprintContent Content,
    string Context,
    long ExpectedVersion,
    string ExpectedSourceVersion
);

public sealed record OpeningBlueprintHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
);

/// <summary>Owns a reusable, Opening-scoped interview structure and its attributable snapshots.</summary>
/// <remarks>Opening/source viewing is required to read; Opening maintenance is required to save. Incomplete budgets and coverage are advisory.
/// Writes check blueprint/source versions and commit audit atomically. Named participants, content selection and candidate assessment are separate flows.</remarks>
public interface IOpeningBlueprintService
{
    Task<OpeningBlueprintDetail> GetAsync(string openingSlug, CancellationToken cancellationToken);
    Task<OpeningBlueprintDetail> SaveAsync(
        string openingSlug,
        SaveOpeningBlueprint request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<OpeningBlueprintHistoryEntry>> GetHistoryAsync(
        string openingSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}
