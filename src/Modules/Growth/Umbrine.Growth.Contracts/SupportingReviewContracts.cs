namespace Umbrine.Growth.Contracts;

public sealed record SupportingReviewSetup(
    Guid Id,
    string PersonSlug,
    string Title,
    string Reason,
    DateOnly DueOn,
    bool IsPartial,
    string? ProfileSlug,
    int? ProfileRevision,
    Guid? ConsolidatorUserId,
    Guid? ApproverUserId,
    IReadOnlyList<ReviewStageSetup> Stages
);

public sealed record SupportingReviewStatus(PerformanceReviewState State, DateTimeOffset? ClosedAt);

/// <summary>Links another module's admitted business case to one ordinary Growth assessment.</summary>
/// <remarks>Callers supply a stable assessment identifier within the tenant and authorize access to their
/// case. Growth independently enforces normal preparation authority and exposes only lifecycle
/// state and closure time through the status projection. Full reads and subsequent writes use IPerformanceReviews.</remarks>
public interface ISupportingPerformanceReviews
{
    /// <summary>Atomically creates and configures one draft, or returns the existing review ID unchanged on retry.</summary>
    Task<Guid> PrepareAsync(SupportingReviewSetup setup, CancellationToken cancellationToken);

    /// <summary>Projects lifecycle state and closure time for the matching person and case after the consumer's admission check.</summary>
    Task<SupportingReviewStatus?> FindStatusAsync(
        Guid id,
        Guid personId,
        CancellationToken cancellationToken
    );
}
