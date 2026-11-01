using System.Text.Json.Serialization;

namespace Umbrine.Hiring.Contracts.Criteria;

[JsonConverter(typeof(JsonStringEnumConverter<CriterionSuggestionAction>))]
public enum CriterionSuggestionAction
{
    Reuse = 1,
    Create = 2,
    Revise = 3,
}

/// <summary>Describes the reconciliation requested independently of linking or creating a revision.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CriterionChangeIntent>))]
public enum CriterionChangeIntent
{
    Extend = 1,
    Reconcile = 2,
}

public sealed record CriterionSuggestion(
    string Key,
    CriterionSuggestionAction Action,
    string CriterionName,
    string Reason,
    string? CriterionSlug,
    int? Revision,
    long? ExpectedVersion,
    CriterionDraft? Content = null,
    CriterionChangeIntent? ChangeIntent = null
)
{
    private CriterionSuggestion()
        : this("", default, "", "", null, null, null) { }
}

public sealed record CriterionCatalogueEntry(
    string Slug,
    long Version,
    bool HasDraft,
    CriterionRevision Revision,
    int? LatestPublishedRevision = null
)
{
    private CriterionCatalogueEntry()
        : this("", 0, false, null!) { }
}
