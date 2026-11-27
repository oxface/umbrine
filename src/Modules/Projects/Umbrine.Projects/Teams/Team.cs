using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Teams;

internal sealed class Team
{
    private readonly List<TeamMember> _members = [];
    private readonly List<ProjectTeamLink> _projectLinks = [];

    private Team() { }

    internal Guid OrganizationId { get; private set; }
    internal Guid Id { get; private set; }
    internal string Name { get; private set; } = null!;
    internal long Version { get; private set; }
    internal IReadOnlyCollection<TeamMember> Members => _members;
    internal IReadOnlyCollection<ProjectTeamLink> ProjectLinks => _projectLinks;

    internal static Team Create(Guid organizationId, Guid id, string name) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            Name = ProjectLabels.Require(name, "projects.team.name-invalid"),
        };

    internal void EnsureRosterContains(IReadOnlyList<Guid> personIds)
    {
        var roster = _members.Select(member => member.PersonId).ToHashSet();
        if (!personIds.All(roster.Contains))
            throw new ProjectTeamConflictException();
    }

    internal bool Rename(string name, string expectedName)
    {
        if (Name != expectedName)
            throw new ProjectTeamConflictException();

        var requested = ProjectLabels.Require(name, "projects.team.name-invalid");
        if (Name == requested)
            return false;

        Name = requested;
        Version++;
        return true;
    }

    internal bool AddMember(Guid personId)
    {
        if (_members.Any(member => member.PersonId == personId))
            return false;

        _members.Add(new(OrganizationId, Id, personId));
        Version++;
        return true;
    }

    internal bool RemoveMember(Guid personId)
    {
        var member = _members.SingleOrDefault(member => member.PersonId == personId);
        if (member is null)
            return false;

        _members.Remove(member);
        Version++;
        return true;
    }

    internal bool Link(Guid projectId)
    {
        if (_projectLinks.Any(link => link.ProjectId == projectId))
            return false;

        _projectLinks.Add(new(OrganizationId, Id, projectId));
        Version++;
        return true;
    }

    internal bool Unlink(Guid projectId)
    {
        var link = _projectLinks.SingleOrDefault(link => link.ProjectId == projectId);
        if (link is null)
            return false;

        _projectLinks.Remove(link);
        Version++;
        return true;
    }
}
