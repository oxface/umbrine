using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Projects;
using Umbrine.Projects.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Projects;

internal static partial class ProjectsEndpoints
{
    internal static IServiceCollection AddProjectsHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<ProjectExceptionHandler>();
        services
            .AddOptions<AssignmentRequestLimits>()
            .BindConfiguration("Projects:AssignmentRequestLimits");
        services
            .AddOptions<ExpertRequestLimits>()
            .BindConfiguration("Projects:ExpertRequestLimits");
        return services.AddProjectsModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        var projects = organization.MapGroup("/projects").WithTags("Projects").ProducesProblem(404);
        var writes = projects
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(422);

        MapReads(projects);
        projects
            .MapGet(
                "/{projectId:guid}/manager",
                (
                    string organizationSlug,
                    Guid projectId,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.GetManagerAsync(projectId, cancellationToken)
            )
            .WithName("GetProjectManager")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{projectId:guid}/manager",
                (
                    string organizationSlug,
                    Guid projectId,
                    ConfigureProjectManager request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.ConfigureManagerAsync(projectId, request, cancellationToken)
            )
            .WithName("ConfigureProjectManager")
            .ProducesProblem(409);
        MapReportingReads(projects);
        MapWrites(writes);
        BaselineImportEndpoints.MapProjects(writes);
        MapReportingWrites(writes);
        MapOwnership(projects, writes);
        MapExpertRequests(projects, writes);
        ExpertOpportunityEndpoints.MapCoordinator(writes);
        ExpertOpportunityEndpoints.MapEmployee(organization);
        MapTeams(projects, writes);
        MapProjectLifecycle(projects, writes);
        MapAssignmentRequests(organization, projects, writes);
        writes
            .MapPost(
                "/{projectId:guid}/assignments/team",
                (
                    string organizationSlug,
                    Guid projectId,
                    AssignProjectTeamMembers request,
                    IProjectAssignments service,
                    CancellationToken cancellationToken
                ) => service.AssignTeamMembersAsync(projectId, request, cancellationToken)
            )
            .WithName("AssignProjectTeamMembers")
            .ProducesProblem(409);
    }

    private static void MapReads(RouteGroupBuilder projects)
    {
        projects
            .MapGet(
                "/catalogue",
                (
                    string organizationSlug,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.GetCatalogueAsync(cancellationToken)
            )
            .WithName("GetProjectCatalogue")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/mine",
                (
                    string organizationSlug,
                    DateOnly workDate,
                    IProjectAssignments service,
                    CancellationToken cancellationToken
                ) => service.ListMyProjectsForDateAsync(workDate, cancellationToken)
            )
            .WithName("ListMyProjectsForDate")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/assignment-candidates",
                (
                    string organizationSlug,
                    IProjectAssignments service,
                    CancellationToken cancellationToken
                ) => service.ListAssignmentCandidatesAsync(cancellationToken)
            )
            .WithName("ListProjectAssignmentCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/{projectId:guid}/assignments",
                (
                    string organizationSlug,
                    Guid projectId,
                    IProjectAssignments service,
                    CancellationToken cancellationToken
                ) => service.ListAssignmentsAsync(projectId, cancellationToken)
            )
            .WithName("ListProjectAssignments")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static void MapWrites(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/customer-accounts",
                (
                    string organizationSlug,
                    CreateCustomerAccount request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.CreateCustomerAccountAsync(request, cancellationToken)
            )
            .WithName("CreateProjectCustomerAccount")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateProject request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.CreateProjectAsync(request, cancellationToken)
            )
            .WithName("CreateProject")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{projectId:guid}/name",
                (
                    string organizationSlug,
                    Guid projectId,
                    RenameProject request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.RenameProjectAsync(projectId, request, cancellationToken)
            )
            .ProducesProblem(409)
            .WithName("RenameProject")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/{projectId:guid}/assignments",
                (
                    string organizationSlug,
                    Guid projectId,
                    CreateProjectAssignment request,
                    IProjectAssignments service,
                    CancellationToken cancellationToken
                ) => service.CreateAssignmentAsync(projectId, request, cancellationToken)
            )
            .WithName("CreateProjectAssignment")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{projectId:guid}/assignments/{assignmentId:guid}/end",
                (
                    string organizationSlug,
                    Guid projectId,
                    Guid assignmentId,
                    EndProjectAssignment request,
                    IProjectAssignments service,
                    CancellationToken cancellationToken
                ) => service.EndAssignmentAsync(projectId, assignmentId, request, cancellationToken)
            )
            .ProducesProblem(409)
            .WithName("EndProjectAssignment")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private sealed class ProjectExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext context,
            Exception exception,
            CancellationToken cancellationToken
        )
        {
            (int Status, string Code)? problem = exception switch
            {
                ProjectNotFoundException => (404, "projects.resource.not-found"),
                ProjectValidationException validation => (422, validation.Code),
                ProjectLimitExceededException limit => (429, limit.Code),
                DepartmentOwnershipConflictException => (409, "projects.ownership.conflict"),
                ProjectNameConflictException => (409, "projects.project.name-conflict"),
                ProjectArticleConflictException => (409, "projects.article.conflict"),
                ProjectManagerConflictException
                or ExpertRequestConflictException
                or ProjectTeamConflictException
                or ProjectImportConflictException => (409, "record.conflict"),
                ProjectReviewerConflictException => (409, "projects.reviewer.conflict"),
                ProjectOvertimeApproverConflictException => (
                    409,
                    "projects.overtime-approver.conflict"
                ),
                ProjectLifecycleConflictException => (409, "projects.project.ending-conflict"),
                AssignmentRequestConflictException => (409, "projects.assignment-request.conflict"),
                ProjectConflictException => (409, "projects.assignment.already-ended"),
                _ => null,
            };
            if (problem is not { } error)
                return false;

            await Results
                .Problem(
                    statusCode: error.Status,
                    title: error.Code,
                    type: $"urn:umbrine:problem:{error.Code}"
                )
                .ExecuteAsync(context);

            return true;
        }
    }
}
