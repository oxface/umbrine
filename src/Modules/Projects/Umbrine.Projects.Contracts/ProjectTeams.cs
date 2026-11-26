namespace Umbrine.Projects.Contracts;

public sealed record ProjectTeam(Guid Id, string Name);

public sealed record ProjectTeamMember(Guid Id, string? DisplayName, string? Slug);

public sealed record TeamProject(Guid Id, string Name);

public sealed record ProjectTeamDetail(
    Guid Id,
    string Name,
    IReadOnlyList<ProjectTeamMember> Members,
    IReadOnlyList<TeamProject> Projects
);

public sealed record CreateProjectTeam(string Name);

public sealed record RenameProjectTeam(string Name, string ExpectedName);

/// <summary>Works with reusable teams and their project links within the selected organization.</summary>
public interface IProjectTeams
{
    /// <summary>Lists teams visible to Projects catalogue and assignment managers.</summary>
    Task<IReadOnlyList<ProjectTeam>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Reads one team's current roster and linked projects.</summary>
    Task<ProjectTeamDetail> GetAsync(Guid teamId, CancellationToken cancellationToken);

    /// <summary>Lists the reusable teams linked to one project.</summary>
    Task<IReadOnlyList<ProjectTeam>> ListForProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an empty team for an assignment manager.</summary>
    Task<ProjectTeam> CreateAsync(CreateProjectTeam request, CancellationToken cancellationToken);

    /// <summary>Renames a team if it still has the expected name.</summary>
    Task<ProjectTeam> RenameAsync(
        Guid teamId,
        RenameProjectTeam request,
        CancellationToken cancellationToken
    );

    /// <summary>Adds an applied Personnel profile to a roster without creating project assignments.</summary>
    Task AddMemberAsync(Guid teamId, Guid personId, CancellationToken cancellationToken);

    /// <summary>Removes a profile from the roster without changing individual assignments.</summary>
    Task RemoveMemberAsync(Guid teamId, Guid personId, CancellationToken cancellationToken);

    /// <summary>Records team participation on a project without assigning the team's members.</summary>
    Task LinkAsync(Guid projectId, Guid teamId, CancellationToken cancellationToken);

    /// <summary>Removes team participation while preserving individual project assignments.</summary>
    Task UnlinkAsync(Guid projectId, Guid teamId, CancellationToken cancellationToken);
}

public sealed class ProjectTeamConflictException() : Exception("The project team has changed.");
