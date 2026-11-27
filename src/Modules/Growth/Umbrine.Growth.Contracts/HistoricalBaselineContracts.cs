using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public static class HistoricalBaselinePermissions
{
    public const string Confirm = "growth.review.confirm-historical-baseline";
}

[JsonConverter(typeof(JsonStringEnumConverter<HistoricalBaselineStatus>))]
public enum HistoricalBaselineStatus
{
    Pending = 1,
    Confirmed = 2,
    SourceChanged = 3,
}

public sealed record RequestHistoricalBaseline(string SkillKey, long ExpectedSourceVersion);

public sealed record ConfirmHistoricalBaseline(
    string SkillSlug,
    int Revision,
    string LevelKey,
    long ExpectedVersion
);

public sealed record HistoricalBaselineEvidence(
    DateOnly AssessedOn,
    string SourceName,
    string SourceReference,
    string SkillName,
    string AssessedLevel,
    string SourceLocation,
    string RubricReference,
    string Narrative,
    string PreviousFindings,
    string NewEvidence,
    string RemainingGaps
);

public sealed record HistoricalBaselineMapping(
    string SkillSlug,
    string SkillName,
    int Revision,
    string LevelKey,
    string LevelLabel,
    string ConfirmedBy,
    DateTimeOffset ConfirmedAt
);

public sealed record HistoricalBaselineSummary(
    Guid Id,
    string SourceSkillKey,
    HistoricalBaselineStatus Status,
    HistoricalBaselineMapping? Mapping
);

public sealed record HistoricalBaselineReviewItem(
    Guid Id,
    long Version,
    string PersonName,
    string SourceName,
    DateOnly AssessedOn,
    string SourceSkillName,
    string SourceRating,
    HistoricalBaselineStatus Status
);

public sealed record HistoricalBaselineReview(
    Guid Id,
    long Version,
    string PersonName,
    HistoricalBaselineEvidence Evidence,
    HistoricalBaselineStatus Status,
    HistoricalBaselineMapping? Mapping
);

public sealed record HistoricalBaselineRubricLevel(string Key, string Label, string Description);

public sealed record HistoricalBaselineRubric(
    string SkillSlug,
    string SkillName,
    int Revision,
    IReadOnlyList<HistoricalBaselineRubricLevel> Levels
);

/// <summary>Lets employees share a rated skill from their own recorded historical assessment.</summary>
public interface IMyHistoricalBaselines
{
    /// <summary>Lists the employee's requests for the source, including stale requests after correction.</summary>
    Task<IReadOnlyList<HistoricalBaselineSummary>> ListOwnAsync(
        string assessmentSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Shares one dated and rated source skill from the requested recorded version.</summary>
    Task<HistoricalBaselineSummary> RequestAsync(
        string assessmentSlug,
        RequestHistoricalBaseline request,
        CancellationToken cancellationToken
    );
}

/// <summary>Supports independent review of source skills an employee explicitly shared.</summary>
public interface IHistoricalBaselineReviews
{
    /// <summary>Pages currently assigned HR's visible requests, with pending work first.</summary>
    Task<PagedResult<HistoricalBaselineReviewItem>> ListAssignedAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the selected skill snapshot to its currently assigned, authorized reviewer.</summary>
    Task<HistoricalBaselineReview> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Lists published rubric choices for a request in the reviewer's scope.</summary>
    Task<PagedResult<HistoricalBaselineRubric>> RubricsAsync(
        Guid id,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Confirms an explicit mapping for the shared skill and records its provenance.</summary>
    Task<HistoricalBaselineReview> ConfirmAsync(
        Guid id,
        ConfirmHistoricalBaseline request,
        CancellationToken cancellationToken
    );
}
