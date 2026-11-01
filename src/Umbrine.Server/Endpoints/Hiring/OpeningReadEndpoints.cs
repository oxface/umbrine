using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningReadEndpoints
{
    internal static void Map(RouteGroupBuilder openings)
    {
        openings
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IOpeningsService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25,
                    string? search = null,
                    string? sort = null,
                    bool descending = false
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex, pageSize),
                        search,
                        sort,
                        descending,
                        cancellationToken
                    )
            )
            .WithName("ListOpenings");
        openings
            .MapGet(
                "/{openingSlug}",
                (
                    string organizationSlug,
                    string openingSlug,
                    IOpeningsService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(openingSlug, cancellationToken)
            )
            .WithName("GetOpening");
        openings
            .MapGet(
                "/{openingSlug}/history",
                (
                    string organizationSlug,
                    string openingSlug,
                    IOpeningsService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25
                ) =>
                    service.GetHistoryAsync(
                        openingSlug,
                        new(pageIndex, pageSize),
                        cancellationToken
                    )
            )
            .WithName("GetOpeningHistory");
    }
}
