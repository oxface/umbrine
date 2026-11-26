using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed class ExpertRequest
{
    private readonly List<ExpertInvitation> invitations = [];

    private ExpertRequest() { }

    internal Guid OrganizationId { get; private set; }
    internal Guid Id { get; private set; }
    internal Guid RequesterUserId { get; private set; }
    internal string RequesterName { get; private set; } = null!;
    internal string Title { get; private set; } = null!;
    internal string Description { get; private set; } = null!;
    internal AssignmentPeriod Window { get; private set; } = null!;
    internal string[] Technologies { get; private set; } = [];
    internal string? DeploymentContext { get; private set; }
    internal string? PreferredProvider { get; private set; }
    internal decimal? ExpectedEffortHours { get; private set; }
    internal ExpertEffortCadence? ExpectedEffortCadence { get; private set; }
    internal bool IsCancelled { get; private set; }
    internal long Version { get; private set; }
    internal IReadOnlyList<ExpertInvitation> Invitations => invitations;

    internal static ExpertRequest Send(
        Guid organizationId,
        Guid requesterUserId,
        string requesterName,
        SendExpertRequest request,
        IReadOnlyList<PersonnelDirectoryEntry> people
    )
    {
        var description = request.Description?.Trim();
        if (description is null or { Length: 0 or > 2000 })
            throw new ProjectValidationException("projects.experts.description-invalid");

        var effort = request.ExpectedEffort;
        if (effort is not null && (effort.Hours <= 0 || !Enum.IsDefined(effort.Cadence)))
            throw new ProjectValidationException("projects.experts.effort-invalid");

        var criteria = ExpertMatchCriteria.Parse(request.Criteria);
        var row = new ExpertRequest
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(),
            RequesterUserId = requesterUserId,
            RequesterName = requesterName,
            Title = ProjectLabels.Require(request.Title, "projects.experts.title-invalid"),
            Description = description,
            Technologies = criteria.Technologies,
            DeploymentContext = criteria.DeploymentContext,
            PreferredProvider = criteria.PreferredProvider,
            Window = AssignmentPeriod.Create(request.StartsOn, request.EndsOn),
            ExpectedEffortHours = effort?.Hours,
            ExpectedEffortCadence = effort?.Cadence,
        };

        foreach (var person in people)
            row.invitations.Add(
                ExpertInvitation.Send(
                    organizationId,
                    row.Id,
                    person.Id,
                    person.UserId!.Value,
                    person.DisplayName
                )
            );

        return row;
    }

    internal ExpertCriteria GetCriteria() =>
        new(Technologies, DeploymentContext, PreferredProvider);

    internal ExpectedExpertEffort? GetExpectedEffort() =>
        ExpectedEffortHours is { } hours && ExpectedEffortCadence is { } cadence
            ? new(hours, cadence)
            : null;

    internal bool Cancel()
    {
        if (IsCancelled)
            return false;

        IsCancelled = true;
        Version++;
        return true;
    }

    internal ExpertInvitation GetInvitation(Guid id) =>
        invitations.SingleOrDefault(invitation => invitation.Id == id)
        ?? throw new ProjectNotFoundException();

    internal void Answer(ExpertInvitation invitation, ExpertInvitationDecision decision)
    {
        EnsureOpen();
        invitation.Answer(decision);
        Version++;
    }

    internal void LinkAssignment(ExpertInvitation invitation, Guid assignmentId)
    {
        EnsureOpen();
        invitation.LinkAssignment(assignmentId);
        Version++;
    }

    internal void EnsureOpen()
    {
        if (IsCancelled)
            throw new ExpertRequestConflictException();
    }
}
