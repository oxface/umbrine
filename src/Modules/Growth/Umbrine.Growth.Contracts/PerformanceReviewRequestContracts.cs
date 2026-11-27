using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<PerformanceReviewRequestStatus>))]
public enum PerformanceReviewRequestStatus
{
    AwaitingHr = 1,
    InPreparation = 2,
    InReview = 3,
    Completed = 4,
    ReviewCancelled = 5,
    Declined = 6,
    Withdrawn = 7,
}

public sealed record SubmitPerformanceReviewRequest(string Note);

public sealed record DeclinePerformanceReviewRequest(string Reason);

public sealed record PerformanceReviewRequestSummary(
    Guid Id,
    string EmployeeName,
    string Note,
    DateTimeOffset RequestedAt,
    PerformanceReviewRequestStatus Status,
    string? DecisionReason,
    Guid? ReviewId
);

public sealed record MyPerformanceReviewRequests(
    bool HasAvailableProfile,
    bool HasPendingRequest,
    PagedResult<PerformanceReviewRequestSummary> Requests
);

/// <summary>Handles private employee requests and their handoff into formal review preparation.</summary>
public interface IPerformanceReviewRequests
{
    /// <summary>Lists the current employee's requests and whether they can send another.</summary>
    Task<MyPerformanceReviewRequests> ListOwnAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Records a request for the caller's active linked Personnel profile.</summary>
    Task<PerformanceReviewRequestSummary> SubmitAsync(
        SubmitPerformanceReviewRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>Withdraws the caller's request while it is still awaiting HR.</summary>
    Task<PerformanceReviewRequestSummary> WithdrawAsync(
        Guid id,
        CancellationToken cancellationToken
    );

    /// <summary>Lists requests for currently assigned employees when the caller can prepare reviews.</summary>
    Task<PagedResult<PerformanceReviewRequestSummary>> ListAssignedAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Creates or opens a request's linked preparation after checking current HR authority.</summary>
    Task<Guid> PrepareRequestedReviewAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Declines a pending request and records the reason for the employee.</summary>
    Task<PerformanceReviewRequestSummary> DeclineAsync(
        Guid id,
        DeclinePerformanceReviewRequest request,
        CancellationToken cancellationToken
    );
}
