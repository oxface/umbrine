using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Projects.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<AssignmentRequestStatus>))]
public enum AssignmentRequestStatus
{
    Pending = 1,
    Assigned = 2,
    Declined = 3,
    Withdrawn = 4,
}

public sealed record ProjectAssignmentRequestItem(
    Guid Id,
    Guid PersonId,
    DateOnly WorkDate,
    string Description,
    DateTimeOffset RequestedAt,
    AssignmentRequestStatus Status,
    Guid? ProjectId,
    Guid? AssignmentId,
    string? DecisionNote
);

public sealed record RequestProjectAssignment(DateOnly WorkDate, string Description);

public sealed record ApproveProjectAssignmentRequest(Guid ProjectId, string Responsibility);

public sealed record DeclineProjectAssignmentRequest(string Reason);

/// <summary>Routes occasional-work requests to authorized assignment managers in the organization.</summary>
public interface IProjectAssignmentRequests
{
    /// <summary>
    /// Reads the pending requests of the caller's linked Personnel record, newest first. The
    /// configured pending cap per person bounds the result; a caller without a linked record
    /// receives an empty list.
    /// </summary>
    Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListMyPendingAsync(
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Reads one page of the caller's decided (assigned, declined or withdrawn) requests, ordered
    /// by request time and then identity, newest first. A caller without a linked Personnel record
    /// receives an empty page. An out-of-range page fails with <see cref="InvalidPageException"/>.
    /// </summary>
    Task<PagedResult<ProjectAssignmentRequestItem>> ListMyHistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Records an employee's work date and description without choosing a project. A person can
    /// hold only one pending request per work date; another pending request for that date fails
    /// with <see cref="ProjectValidationException"/> code
    /// <c>projects.assignment-request.already-pending</c>, including when a concurrent duplicate
    /// is rejected by the database. Withdrawn, declined or assigned requests do not block the date.
    /// The work date must fall from the requester's earliest open reporting month through the
    /// configured days after today, otherwise the call fails with code
    /// <c>projects.assignment-request.date-out-of-range</c>. A person can hold a configured maximum
    /// of pending requests; another fails with <c>projects.assignment-request.too-many-pending</c>
    /// until one is withdrawn, declined or assigned.
    /// </summary>
    Task<ProjectAssignmentRequestItem> RequestAsync(
        RequestProjectAssignment request,
        CancellationToken cancellationToken
    );

    /// <summary>Withdraws the caller's pending request.</summary>
    Task<ProjectAssignmentRequestItem> WithdrawAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the organization's pending requests, newest first. Requires assignment management
    /// permission; callers without it are denied access.
    /// </summary>
    Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListPendingAsync(
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Reads one page of the organization's decided (assigned, declined or withdrawn) requests,
    /// ordered by request time and then identity, newest first. Requires assignment management
    /// permission. An out-of-range page fails with <see cref="InvalidPageException"/>.
    /// </summary>
    Task<PagedResult<ProjectAssignmentRequestItem>> ListHistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Resolves a pending request and creates an ordinary assignment on the requested date.</summary>
    Task<ProjectAssignmentRequestItem> ApproveAsync(
        Guid id,
        ApproveProjectAssignmentRequest request,
        CancellationToken cancellationToken
    );

    /// <summary>Declines a pending request with a reason visible to its requester.</summary>
    Task<ProjectAssignmentRequestItem> DeclineAsync(
        Guid id,
        DeclineProjectAssignmentRequest request,
        CancellationToken cancellationToken
    );
}

public sealed class AssignmentRequestConflictException()
    : Exception("The assignment request was already decided.");
