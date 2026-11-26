using Umbrine.Projects.Contracts;

namespace Umbrine.Server.Endpoints.Projects;

internal static partial class ProjectsEndpoints
{
    private static void MapOwnership(RouteGroupBuilder projects, RouteGroupBuilder writes)
    {
        const string accountOwnership = "/customer-accounts/{accountId:guid}/ownership";
        const string projectOwnership = "/{projectId:guid}/ownership";

        projects
            .MapGet(
                accountOwnership,
                (
                    string organizationSlug,
                    Guid accountId,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.GetCustomerAccountOwnershipAsync(accountId, cancellationToken)
            )
            .WithName("GetCustomerAccountOwnership")
            .ProducesProblem(403)
            .Produces(StatusCodes.Status307TemporaryRedirect);

        projects
            .MapGet(
                projectOwnership,
                (
                    string organizationSlug,
                    Guid projectId,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.GetProjectOwnershipAsync(projectId, cancellationToken)
            )
            .WithName("GetProjectOwnership")
            .ProducesProblem(403)
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPut(
                accountOwnership,
                (
                    string organizationSlug,
                    Guid accountId,
                    ChangeDepartmentOwnership request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) =>
                    service.TransferCustomerAccountOwnershipAsync(
                        accountId,
                        request,
                        cancellationToken
                    )
            )
            .WithName("TransferCustomerAccountOwnership")
            .ProducesProblem(403)
            .ProducesProblem(409)
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPut(
                projectOwnership,
                (
                    string organizationSlug,
                    Guid projectId,
                    ChangeDepartmentOwnership request,
                    IProjectCatalogue service,
                    CancellationToken cancellationToken
                ) => service.TransferProjectOwnershipAsync(projectId, request, cancellationToken)
            )
            .WithName("TransferProjectOwnership")
            .ProducesProblem(403)
            .ProducesProblem(409)
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
