using Umbrine.Projects.Contracts;

namespace Umbrine.Server.Endpoints.Projects;

internal static partial class ProjectsEndpoints
{
    private static void MapReportingReads(RouteGroupBuilder projects)
    {
        projects
            .MapGet(
                "/reviewer-candidates",
                (
                    string organizationSlug,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.ListReviewerCandidatesAsync(cancellationToken)
            )
            .WithName("ListProjectReviewerCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/{projectId:guid}/time-report-reviewer",
                (
                    string organizationSlug,
                    Guid projectId,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.GetTimeReportReviewerAsync(projectId, cancellationToken)
            )
            .WithName("GetProjectTimeReportReviewer")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        projects
            .MapGet(
                "/{projectId:guid}/overtime-approver",
                (
                    string organizationSlug,
                    Guid projectId,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.GetOvertimeApproverAsync(projectId, cancellationToken)
            )
            .WithName("GetProjectOvertimeApprover")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static void MapReportingWrites(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/{projectId:guid}/articles",
                (
                    string organizationSlug,
                    Guid projectId,
                    AddProjectArticle request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.AddArticleAsync(projectId, request, cancellationToken)
            )
            .WithName("AddProjectArticle")
            .ProducesProblem(409)
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{projectId:guid}/articles/{articleId:guid}/name",
                (
                    string organizationSlug,
                    Guid projectId,
                    Guid articleId,
                    RenameProjectArticle request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.RenameArticleAsync(projectId, articleId, request, cancellationToken)
            )
            .WithName("RenameProjectArticle")
            .ProducesProblem(409)
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{projectId:guid}/time-report-reviewer",
                (
                    string organizationSlug,
                    Guid projectId,
                    ConfigureProjectTimeReportReviewer request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.ConfigureTimeReportReviewerAsync(projectId, request, cancellationToken)
            )
            .WithName("ConfigureProjectTimeReportReviewer")
            .ProducesProblem(409)
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{projectId:guid}/overtime-approver",
                (
                    string organizationSlug,
                    Guid projectId,
                    ConfigureProjectOvertimeApprover request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.ConfigureOvertimeApproverAsync(projectId, request, cancellationToken)
            )
            .WithName("ConfigureProjectOvertimeApprover")
            .ProducesProblem(409)
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
