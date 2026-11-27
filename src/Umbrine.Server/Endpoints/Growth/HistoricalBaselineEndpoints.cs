using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class HistoricalBaselineEndpoints
{
    internal static void Map(RouteGroupBuilder growth)
    {
        var own = growth.MapGroup("/me/assessment-history/{assessmentSlug}/baselines");
        own.MapGet(
                "",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    IMyHistoricalBaselines service,
                    CancellationToken cancellationToken
                ) => service.ListOwnAsync(assessmentSlug, cancellationToken)
            )
            .WithName("ListMyHistoricalBaselines")
            .ProducesProblem(403)
            .ProducesProblem(404);
        own.MapPost(
                "",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    RequestHistoricalBaseline request,
                    IMyHistoricalBaselines service,
                    CancellationToken cancellationToken
                ) => service.RequestAsync(assessmentSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("RequestHistoricalBaseline")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);

        var assigned = growth.MapGroup("/baseline-confirmations");
        assigned
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IHistoricalBaselineReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAssignedAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListAssignedHistoricalBaselines")
            .ProducesProblem(403);
        assigned
            .MapGet(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IHistoricalBaselineReviews service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(id, cancellationToken)
            )
            .WithName("GetAssignedHistoricalBaseline")
            .ProducesProblem(403)
            .ProducesProblem(404);
        assigned
            .MapGet(
                "/{id:guid}/rubrics",
                (
                    string organizationSlug,
                    Guid id,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IHistoricalBaselineReviews service,
                    CancellationToken cancellationToken
                ) =>
                    service.RubricsAsync(
                        id,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListHistoricalBaselineRubrics")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(422);
        assigned
            .MapPost(
                "/{id:guid}/confirm",
                (
                    string organizationSlug,
                    Guid id,
                    ConfirmHistoricalBaseline request,
                    IHistoricalBaselineReviews service,
                    CancellationToken cancellationToken
                ) => service.ConfirmAsync(id, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ConfirmHistoricalBaseline")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }
}
