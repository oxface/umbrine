namespace Umbrine.Projects.Teams;

internal sealed class ProjectTeamLink(Guid organizationId, Guid teamId, Guid projectId)
{
    internal Guid OrganizationId { get; private set; } = organizationId;
    internal Guid TeamId { get; private set; } = teamId;
    internal Guid ProjectId { get; private set; } = projectId;
}
