using Umbrine.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Projects;

internal static partial class ProjectsEndpoints
{
    private static void MapProjectLifecycle(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/{projectId:guid}/ending",
                (
                    string organizationSlug,
                    Guid projectId,
                    DateOnly endsOn,
                    IProjectLifecycle service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(projectId, endsOn, cancellationToken)
            )
            .WithName("PreviewProjectEnding")
            .ProducesProblem(422);

        writes
            .MapPost(
                "/{projectId:guid}/complete",
                (
                    string organizationSlug,
                    Guid projectId,
                    CompleteProject request,
                    IProjectLifecycle service,
                    CancellationToken cancellationToken
                ) => service.CompleteAsync(projectId, request, cancellationToken)
            )
            .WithName("CompleteProject")
            .ProducesProblem(409);

        writes
            .MapPost(
                "/{projectId:guid}/cancel",
                (
                    string organizationSlug,
                    Guid projectId,
                    CancelProject request,
                    IProjectLifecycle service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(projectId, request, cancellationToken)
            )
            .WithName("CancelProject")
            .ProducesProblem(409);

        writes
            .MapPost(
                "/customer-accounts/{accountId:guid}/close",
                (
                    string organizationSlug,
                    Guid accountId,
                    IProjectLifecycle service,
                    CancellationToken cancellationToken
                ) => service.CloseCustomerAccountAsync(accountId, cancellationToken)
            )
            .WithName("CloseCustomerAccount")
            .ProducesProblem(409);
    }

    private static void MapAssignmentRequests(
        RouteGroupBuilder organization,
        RouteGroupBuilder reads,
        RouteGroupBuilder writes
    )
    {
        reads
            .MapGet(
                "/assignment-requests",
                (
                    string organizationSlug,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.ListPendingAsync(cancellationToken)
            )
            .WithName("ListProjectAssignmentRequests");
        reads
            .MapGet(
                "/assignment-requests/history",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.ListHistoryAsync(page, cancellationToken)
            )
            .WithName("ListProjectAssignmentRequestHistory")
            .ProducesProblem(422);

        var decisions = writes.MapGroup("/assignment-requests/{id:guid}").ProducesProblem(409);
        decisions
            .MapPost(
                "/approve",
                (
                    string organizationSlug,
                    Guid id,
                    ApproveProjectAssignmentRequest request,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.ApproveAsync(id, request, cancellationToken)
            )
            .WithName("ApproveProjectAssignmentRequest");
        decisions
            .MapPost(
                "/decline",
                (
                    string organizationSlug,
                    Guid id,
                    DeclineProjectAssignmentRequest request,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.DeclineAsync(id, request, cancellationToken)
            )
            .WithName("DeclineProjectAssignmentRequest");

        var employee = organization
            .MapGroup("/employee/project-assignment-requests")
            .WithTags("Projects")
            .ProducesProblem(404);
        employee
            .MapGet(
                "/pending",
                (
                    string organizationSlug,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.ListMyPendingAsync(cancellationToken)
            )
            .WithName("ListMyPendingProjectAssignmentRequests");
        employee
            .MapGet(
                "/history",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.ListMyHistoryAsync(page, cancellationToken)
            )
            .WithName("ListMyProjectAssignmentRequestHistory")
            .ProducesProblem(422);

        var employeeWrites = employee
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(422);
        employeeWrites
            .MapPost(
                "",
                (
                    string organizationSlug,
                    RequestProjectAssignment request,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.RequestAsync(request, cancellationToken)
            )
            .WithName("RequestProjectAssignment");
        employeeWrites
            .MapPost(
                "/{id:guid}/withdraw",
                (
                    string organizationSlug,
                    Guid id,
                    IProjectAssignmentRequests service,
                    CancellationToken cancellationToken
                ) => service.WithdrawAsync(id, cancellationToken)
            )
            .WithName("WithdrawProjectAssignmentRequest")
            .ProducesProblem(409);
    }
}
