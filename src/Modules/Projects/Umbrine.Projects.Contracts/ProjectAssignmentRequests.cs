using System.Text.Json.Serialization;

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
    /// <summary>Reads only the caller's linked Personnel record's requests.</summary>
    Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListMineAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Records an employee's work date and description without choosing a project.</summary>
    Task<ProjectAssignmentRequestItem> RequestAsync(
        RequestProjectAssignment request,
        CancellationToken cancellationToken
    );

    /// <summary>Withdraws the caller's pending request.</summary>
    Task<ProjectAssignmentRequestItem> WithdrawAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Reads the organization queue with assignment management permission.</summary>
    Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListQueueAsync(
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
