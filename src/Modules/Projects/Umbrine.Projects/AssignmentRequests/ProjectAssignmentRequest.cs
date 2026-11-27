using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.AssignmentRequests;

internal sealed class ProjectAssignmentRequest
{
    private ProjectAssignmentRequest() { }

    internal Guid OrganizationId { get; private init; }
    internal Guid Id { get; private init; }
    internal Guid PersonId { get; private init; }
    internal DateOnly WorkDate { get; private init; }
    internal string Description { get; private init; } = null!;
    internal DateTimeOffset RequestedAt { get; private init; }
    internal AssignmentRequestStatus Status { get; private set; } = AssignmentRequestStatus.Pending;
    internal Guid? ProjectId { get; private set; }
    internal Guid? AssignmentId { get; private set; }
    internal DateTimeOffset? DecidedAt { get; private set; }
    internal string? DecisionNote { get; private set; }

    internal static ProjectAssignmentRequest Create(
        Guid organizationId,
        Guid personId,
        RequestProjectAssignment request,
        DateTimeOffset now
    )
    {
        if (request.WorkDate == default)
            throw new ProjectValidationException("projects.assignment-request.date-invalid");

        return new()
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(now),
            PersonId = personId,
            WorkDate = request.WorkDate,
            Description = RequireText(
                request.Description,
                "projects.assignment-request.description-invalid"
            ),
            RequestedAt = now,
        };
    }

    internal void EnsurePending()
    {
        if (Status != AssignmentRequestStatus.Pending)
            throw new AssignmentRequestConflictException();
    }

    internal void Assign(ProjectAssignment assignment, DateTimeOffset now)
    {
        EnsurePending();
        if (
            assignment.PersonId != PersonId
            || assignment.StartsOn != WorkDate
            || assignment.EndsOn != WorkDate
        )
            throw new InvalidOperationException(
                "The assignment must cover the requester and requested work date."
            );

        Status = AssignmentRequestStatus.Assigned;
        DecidedAt = now;
        ProjectId = assignment.ProjectId;
        AssignmentId = assignment.Id;
    }

    internal void Decline(string? reason, DateTimeOffset now)
    {
        EnsurePending();
        DecisionNote = RequireText(reason, "projects.assignment-request.reason-invalid");
        Status = AssignmentRequestStatus.Declined;
        DecidedAt = now;
    }

    internal void Withdraw()
    {
        EnsurePending();
        Status = AssignmentRequestStatus.Withdrawn;
    }

    private static string RequireText(string? text, string errorCode)
    {
        var value = text?.Trim();
        return value is { Length: > 0 and <= 500 }
            ? value
            : throw new ProjectValidationException(errorCode);
    }
}
