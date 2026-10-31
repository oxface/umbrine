using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CriterionReadEndpoints
{
    internal static void Map(RouteGroupBuilder criteria)
    {
        criteria
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    string? state,
                    string? sort,
                    bool? descending,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        state,
                        sort,
                        descending ?? false,
                        cancellationToken
                    )
            )
            .WithName("ListCriteria");
        criteria
            .MapGet(
                "/{criterionSlug}",
                (
                    string organizationSlug,
                    string criterionSlug,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(criterionSlug, cancellationToken)
            )
            .WithName("GetCriterion");
        criteria
            .MapGet(
                "/{criterionSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string criterionSlug,
                    int number,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) => service.GetRevisionAsync(criterionSlug, number, cancellationToken)
            )
            .WithName("GetCriterionRevision");
        criteria
            .MapGet(
                "/{criterionSlug}/history",
                (
                    string organizationSlug,
                    string criterionSlug,
                    int? pageIndex,
                    int? pageSize,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) =>
                    service.GetHistoryAsync(
                        criterionSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetCriterionHistory");
    }
}
