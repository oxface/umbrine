using Umbrine.Projects.Contracts;

namespace Umbrine.Server.Endpoints.Projects;

internal static partial class ProjectsEndpoints
{
    private static void MapTeams(RouteGroupBuilder projects, RouteGroupBuilder writes)
    {
        projects
            .MapGet(
                "/teams",
                (
                    string organizationSlug,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(cancellationToken)
            )
            .WithName("ListProjectTeams")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/teams/{teamId:guid}",
                (
                    string organizationSlug,
                    Guid teamId,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(teamId, cancellationToken)
            )
            .WithName("GetProjectTeam")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/{projectId:guid}/teams",
                (
                    string organizationSlug,
                    Guid projectId,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) => service.ListForProjectAsync(projectId, cancellationToken)
            )
            .WithName("ListTeamsForProject")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var teamWrites = writes.MapGroup("/teams").ProducesProblem(409);
        teamWrites
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateProjectTeam request,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .WithName("CreateProjectTeam");
        teamWrites
            .MapPut(
                "/{teamId:guid}/name",
                (
                    string organizationSlug,
                    Guid teamId,
                    RenameProjectTeam request,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) => service.RenameAsync(teamId, request, cancellationToken)
            )
            .WithName("RenameProjectTeam");
        teamWrites
            .MapPut(
                "/{teamId:guid}/members/{personId:guid}",
                async (
                    string organizationSlug,
                    Guid teamId,
                    Guid personId,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.AddMemberAsync(teamId, personId, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("AddProjectTeamMember");
        teamWrites
            .MapDelete(
                "/{teamId:guid}/members/{personId:guid}",
                async (
                    string organizationSlug,
                    Guid teamId,
                    Guid personId,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.RemoveMemberAsync(teamId, personId, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("RemoveProjectTeamMember");

        var links = writes.MapGroup("/{projectId:guid}/teams/{teamId:guid}").ProducesProblem(409);
        links
            .MapPut(
                "",
                async (
                    string organizationSlug,
                    Guid projectId,
                    Guid teamId,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.LinkAsync(projectId, teamId, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("LinkProjectTeam");
        links
            .MapDelete(
                "",
                async (
                    string organizationSlug,
                    Guid projectId,
                    Guid teamId,
                    IProjectTeams service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.UnlinkAsync(projectId, teamId, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("UnlinkProjectTeam");
    }
}
