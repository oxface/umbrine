using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Teams;

internal sealed class ProjectTeamOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IPersonnelDirectory personnel,
    ProjectHistory history
) : IProjectTeams
{
    public async Task<IReadOnlyList<ProjectTeam>> ListAsync(CancellationToken cancellationToken)
    {
        await EnsureCanReadAsync(cancellationToken);
        return await SummariesAsync(db.Teams, cancellationToken);
    }

    public async Task<ProjectTeamDetail> GetAsync(Guid teamId, CancellationToken cancellationToken)
    {
        await EnsureCanReadAsync(cancellationToken);
        var team = await FindAsync(
            db.Teams.AsNoTracking().Include(team => team.Members),
            teamId,
            cancellationToken
        );

        var people =
            team.Members.Count == 0
                ? new Dictionary<Guid, PersonnelDirectoryEntry>()
                : (await personnel.ListAsync(cancellationToken)).ToDictionary(person => person.Id);
        var roster = team
            .Members.Select(member =>
            {
                var person = people.GetValueOrDefault(member.PersonId);
                return new ProjectTeamMember(member.PersonId, person?.DisplayName, person?.Slug);
            })
            .OrderBy(member => member.DisplayName is null)
            .ThenBy(member => member.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(member => member.Id)
            .ToArray();
        var linkedIds = db
            .ProjectTeams.Where(link => link.TeamId == teamId)
            .Select(link => link.ProjectId);
        var projects = await db
            .Projects.Where(project => linkedIds.Contains(project.Id))
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new TeamProject(project.Id, project.Name))
            .ToArrayAsync(cancellationToken);

        return new(team.Id, team.Name, roster, projects);
    }

    public async Task<IReadOnlyList<ProjectTeam>> ListForProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanReadAsync(cancellationToken);
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var teamIds = db
            .ProjectTeams.Where(link => link.ProjectId == projectId)
            .Select(link => link.TeamId);

        return await SummariesAsync(
            db.Teams.Where(team => teamIds.Contains(team.Id)),
            cancellationToken
        );
    }

    public async Task<ProjectTeam> CreateAsync(
        CreateProjectTeam request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var team = Team.Create(db.OrganizationId, Guid.CreateVersion7(), request.Name);
        db.Teams.Add(team);

        var result = new ProjectTeam(team.Id, team.Name);
        await history.SaveAsync(
            "projects.team.created",
            "team",
            team.Id,
            result,
            cancellationToken
        );
        return result;
    }

    public async Task<ProjectTeam> RenameAsync(
        Guid teamId,
        RenameProjectTeam request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var team = await FindAsync(db.Teams, teamId, cancellationToken);
        var previousName = team.Name;
        if (team.Rename(request.Name, request.ExpectedName))
            await RecordChangeAsync(
                "projects.team.renamed",
                teamId,
                new { PreviousName = previousName, team.Name },
                cancellationToken
            );

        return new(team.Id, team.Name);
    }

    public async Task AddMemberAsync(
        Guid teamId,
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var team = await FindAsync(
            db.Teams.Include(team => team.Members),
            teamId,
            cancellationToken
        );
        if (!(await personnel.ListAsync(cancellationToken)).Any(person => person.Id == personId))
            throw new ProjectNotFoundException();

        if (team.AddMember(personId))
            await RecordChangeAsync(
                "projects.team.member-added",
                teamId,
                new { PersonId = personId },
                cancellationToken
            );

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RemoveMemberAsync(
        Guid teamId,
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var team = await FindAsync(
            db.Teams.Include(team => team.Members),
            teamId,
            cancellationToken
        );
        if (team.RemoveMember(personId))
            await RecordChangeAsync(
                "projects.team.member-removed",
                teamId,
                new { PersonId = personId },
                cancellationToken
            );

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task LinkAsync(Guid projectId, Guid teamId, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var project =
            await db
                .Projects.AsNoTracking()
                .SingleOrDefaultAsync(project => project.Id == projectId, cancellationToken)
            ?? throw new ProjectNotFoundException();
        project.EnsureActive();
        var team = await FindAsync(
            db.Teams.Include(team => team.ProjectLinks),
            teamId,
            cancellationToken
        );
        if (team.Link(projectId))
            await RecordChangeAsync(
                "projects.team.project-linked",
                teamId,
                new { ProjectId = projectId },
                cancellationToken
            );

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UnlinkAsync(Guid projectId, Guid teamId, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        await EnsureProjectExistsAsync(projectId, cancellationToken);
        var team = await FindAsync(
            db.Teams.Include(team => team.ProjectLinks),
            teamId,
            cancellationToken
        );
        if (team.Unlink(projectId))
            await RecordChangeAsync(
                "projects.team.project-unlinked",
                teamId,
                new { ProjectId = projectId },
                cancellationToken
            );

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task RecordChangeAsync<T>(
        string action,
        Guid teamId,
        T detail,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await history.SaveAsync(action, "team", teamId, detail, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectTeamConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_team_members" or "PK_project_teams",
                    }
            )
        {
            throw new ProjectTeamConflictException();
        }
    }

    private async Task EnsureCanReadAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            !effective.Contains(ProjectPermissions.ManageAssignments)
            && !effective.Contains(ProjectPermissions.ManageCatalogue)
        )
            throw new AccessDeniedException();
    }

    private async Task EnsureCanManageAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageAssignments,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private async Task EnsureProjectExistsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(project => project.Id == projectId, cancellationToken))
            throw new ProjectNotFoundException();
    }

    private static async Task<Team> FindAsync(
        IQueryable<Team> teams,
        Guid teamId,
        CancellationToken cancellationToken
    ) =>
        await teams.SingleOrDefaultAsync(team => team.Id == teamId, cancellationToken)
        ?? throw new ProjectNotFoundException();

    private static Task<ProjectTeam[]> SummariesAsync(
        IQueryable<Team> teams,
        CancellationToken cancellationToken
    ) =>
        teams
            .OrderBy(team => team.Name)
            .ThenBy(team => team.Id)
            .Select(team => new ProjectTeam(team.Id, team.Name))
            .ToArrayAsync(cancellationToken);
}
