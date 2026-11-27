using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class PerformanceReviewRequestEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/mine",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IPerformanceReviewRequests service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListOwnAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyPerformanceReviewRequests");
        group
            .MapGet(
                "/assigned",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IPerformanceReviewRequests service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAssignedAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListAssignedPerformanceReviewRequests")
            .ProducesProblem(403);

        var writes = group.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "/mine",
                (
                    string organizationSlug,
                    SubmitPerformanceReviewRequest request,
                    IPerformanceReviewRequests service,
                    CancellationToken cancellationToken
                ) => service.SubmitAsync(request, cancellationToken)
            )
            .WithName("SubmitPerformanceReviewRequest")
            .ProducesProblem(403)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/mine/{id:guid}/withdraw",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviewRequests service,
                    CancellationToken cancellationToken
                ) => service.WithdrawAsync(id, cancellationToken)
            )
            .WithName("WithdrawPerformanceReviewRequest")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409);
        writes
            .MapPost(
                "/assigned/{id:guid}/prepare",
                (
                    string organizationSlug,
                    Guid id,
                    IPerformanceReviewRequests service,
                    CancellationToken cancellationToken
                ) => service.PrepareRequestedReviewAsync(id, cancellationToken)
            )
            .WithName("PrepareRequestedPerformanceReview")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/assigned/{id:guid}/decline",
                (
                    string organizationSlug,
                    Guid id,
                    DeclinePerformanceReviewRequest request,
                    IPerformanceReviewRequests service,
                    CancellationToken cancellationToken
                ) => service.DeclineAsync(id, request, cancellationToken)
            )
            .WithName("DeclinePerformanceReviewRequest")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }
}
