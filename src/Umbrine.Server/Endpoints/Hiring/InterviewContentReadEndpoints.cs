using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewContentReadEndpoints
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
                    InterviewContentKind? kind,
                    string? criterionSlug,
                    string? sort,
                    bool? descending,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        state,
                        kind,
                        sort,
                        descending ?? false,
                        cancellationToken,
                        criterionSlug
                    )
            )
            .WithName("ListInterviewContent");
        criteria
            .MapGet(
                "/criteria",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    string? state,
                    string? sort,
                    bool? descending,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListCriteriaAsync(
                        new(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        state,
                        sort,
                        descending ?? false,
                        cancellationToken
                    )
            )
            .WithName("ListInterviewContentCriteria");
        criteria
            .MapGet(
                "/exclusions",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? criterionSlug,
                    IInterviewContentExclusions exclusions,
                    CancellationToken cancellationToken
                ) =>
                    exclusions.ListAsync(
                        new(pageIndex ?? 0, pageSize ?? 25),
                        criterionSlug,
                        cancellationToken
                    )
            )
            .WithName("ListInterviewContentExclusions");
        criteria
            .MapGet(
                "/{itemSlug}",
                (
                    string organizationSlug,
                    string itemSlug,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(itemSlug, cancellationToken)
            )
            .WithName("GetInterviewContent");
        criteria
            .MapGet(
                "/{itemSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string itemSlug,
                    int number,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) => service.GetRevisionAsync(itemSlug, number, cancellationToken)
            )
            .WithName("GetInterviewContentRevision");
        criteria
            .MapGet(
                "/{itemSlug}/history",
                (
                    string organizationSlug,
                    string itemSlug,
                    int? pageIndex,
                    int? pageSize,
                    IInterviewContentService service,
                    CancellationToken cancellationToken
                ) =>
                    service.GetHistoryAsync(
                        itemSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetInterviewContentHistory");
    }
}
