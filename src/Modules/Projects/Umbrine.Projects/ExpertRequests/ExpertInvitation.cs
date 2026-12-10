using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed class ExpertInvitation
{
    private ExpertInvitation() { }

    internal Guid OrganizationId { get; private set; }
    internal Guid Id { get; private set; }
    internal Guid RequestId { get; private set; }
    internal Guid PersonId { get; private set; }
    internal Guid UserId { get; private set; }
    internal string DisplayName { get; private set; } = null!;
    internal ExpertInvitationStatus Status { get; private set; }
    internal DateTimeOffset? RespondedAt { get; private set; }
    internal Guid? AssignmentId { get; private set; }

    /// <summary>When the invitation was created; the daily invitation budget counts by this time.</summary>
    internal DateTimeOffset SentAt { get; private set; }

    internal static ExpertInvitation Send(
        Guid organizationId,
        Guid requestId,
        Guid personId,
        Guid userId,
        string displayName,
        DateTimeOffset sentAt
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(),
            RequestId = requestId,
            PersonId = personId,
            UserId = userId,
            DisplayName = displayName,
            Status = ExpertInvitationStatus.Pending,
            SentAt = sentAt,
        };

    internal void Answer(ExpertInvitationDecision decision, DateTimeOffset? respondedAt = null)
    {
        if (Status != ExpertInvitationStatus.Pending)
            throw new ExpertRequestConflictException();

        Status = decision switch
        {
            ExpertInvitationDecision.Accept => ExpertInvitationStatus.Accepted,
            ExpertInvitationDecision.Decline => ExpertInvitationStatus.Declined,
            _ => throw new ProjectValidationException("projects.experts.decision-invalid"),
        };
        RespondedAt = respondedAt;
    }

    internal void LinkAssignment(Guid assignmentId)
    {
        if (Status != ExpertInvitationStatus.Accepted || AssignmentId.HasValue)
            throw new ExpertRequestConflictException();

        AssignmentId = assignmentId;
    }
}
