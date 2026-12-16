using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed class ExpertRequest
{
    private readonly List<ExpertInvitation> invitations = [];

    private readonly List<ExpertInterest> responses = [];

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
    internal DateOnly? InterestDeadline { get; private set; }
    internal bool OpportunityClosed { get; private set; }
    internal Guid[] OpportunityAudiencePersonIds { get; private set; } = [];
    internal IReadOnlyList<ExpertInterest> Responses => responses;
    internal bool IsCancelled { get; private set; }
    internal long Version { get; private set; }
    internal IReadOnlyList<ExpertInvitation> Invitations => invitations;

    internal static ExpertRequest Send(
        Guid organizationId,
        Guid requesterUserId,
        string requesterName,
        SendExpertRequest request,
        IReadOnlyList<PersonnelDirectoryEntry> people,
        DateTimeOffset now
    )
    {
        var row = Create(organizationId, requesterUserId, requesterName, request);
        foreach (var person in people)
            row.invitations.Add(
                ExpertInvitation.Send(
                    organizationId,
                    row.Id,
                    person.Id,
                    person.UserId!.Value,
                    person.DisplayName,
                    now
                )
            );

        return row;
    }

    private static ExpertRequest Create(
        Guid organizationId,
        Guid requesterUserId,
        string requesterName,
        SendExpertRequest request
    )
    {
        var description = request.Description?.Trim();
        if (description is null or { Length: 0 or > 2000 })
            throw new ProjectValidationException("projects.experts.description-invalid");

        var effort = request.ExpectedEffort;
        if (effort is not null && (effort.Hours <= 0 || !Enum.IsDefined(effort.Cadence)))
            throw new ProjectValidationException("projects.experts.effort-invalid");

        var criteria = ExpertMatchCriteria.Parse(request.Criteria);
        return new ExpertRequest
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
    }

    internal static ExpertRequest Publish(
        Guid organizationId,
        Guid requesterUserId,
        string requesterName,
        PublishExpertOpportunity request,
        Guid[] audience,
        DateOnly today
    )
    {
        if (request.InterestDeadline < today || request.InterestDeadline > request.EndsOn)
            throw new ProjectValidationException("projects.experts.interest-deadline-invalid");

        var item = Create(
            organizationId,
            requesterUserId,
            requesterName,
            new(
                request.Title,
                request.Description,
                request.StartsOn,
                request.EndsOn,
                [],
                request.Criteria,
                request.ExpectedEffort
            )
        );
        item.InterestDeadline = request.InterestDeadline;
        item.OpportunityAudiencePersonIds = audience;
        return item;
    }

    internal bool IsTakingInterest(DateOnly today) =>
        !IsCancelled && !OpportunityClosed && InterestDeadline is { } deadline && today <= deadline;

    internal void ExpressInterest(PersonnelDirectoryEntry person, string? note, DateOnly today)
    {
        if (!IsTakingInterest(today) || responses.Any(response => response.PersonId == person.Id))
            throw new ExpertRequestConflictException();

        responses.Add(ExpertInterest.Express(OrganizationId, Id, person, note));
        Version++;
    }

    internal void WithdrawInterest(ExpertInterest response)
    {
        response.Withdraw();
        Version++;
    }

    internal void SelectInterested(ExpertInterest response, DateTimeOffset now)
    {
        EnsureOpportunityOpen();
        response.Select();
        var invitation = ExpertInvitation.Send(
            OrganizationId,
            Id,
            response.PersonId,
            response.UserId,
            response.DisplayName,
            now
        );
        invitation.Answer(ExpertInvitationDecision.Accept);
        invitations.Add(invitation);
        Version++;
    }

    internal void CloseOpportunity()
    {
        EnsureOpportunityOpen();
        OpportunityClosed = true;
        Version++;
    }

    private void EnsureOpportunityOpen()
    {
        EnsureOpen();
        if (InterestDeadline is null || OpportunityClosed)
            throw new ExpertRequestConflictException();
    }

    internal ExpertCriteria GetCriteria() =>
        new([.. Technologies], DeploymentContext, PreferredProvider);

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

    /// <summary>An unanswered invitation whose request window ended before <paramref name="today"/>.</summary>
    internal bool IsExpired(ExpertInvitation invitation, DateOnly today) =>
        invitation.Status == ExpertInvitationStatus.Pending
        && Window.EndsOn is { } endsOn
        && endsOn < today;

    internal ExpertInvitation GetInvitation(Guid id) =>
        invitations.SingleOrDefault(invitation => invitation.Id == id)
        ?? throw new ProjectNotFoundException();

    internal void Answer(
        ExpertInvitation invitation,
        ExpertInvitationDecision decision,
        DateTimeOffset respondedAt
    )
    {
        EnsureOpen();
        invitation.Answer(decision, respondedAt);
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
