namespace Umbrine.Projects.Teams;

internal sealed class TeamMember(Guid organizationId, Guid teamId, Guid personId)
{
    internal Guid OrganizationId { get; private set; } = organizationId;
    internal Guid TeamId { get; private set; } = teamId;
    internal Guid PersonId { get; private set; } = personId;
}
