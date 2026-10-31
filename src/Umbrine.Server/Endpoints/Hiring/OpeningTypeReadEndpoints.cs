using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningTypeReadEndpoints
{
    internal static void Map(RouteGroupBuilder types)
    {
        types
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
                    IOpeningTypesService service,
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
            .WithName("ListOpeningTypes");
        types
            .MapGet(
                "/{openingTypeSlug}",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(openingTypeSlug, cancellationToken)
            )
            .WithName("GetOpeningType");
        types
            .MapGet(
                "/{openingTypeSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    int number,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) => service.GetRevisionAsync(openingTypeSlug, number, cancellationToken)
            )
            .WithName("GetOpeningTypeRevision");
        types
            .MapGet(
                "/{openingTypeSlug}/history",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    int? pageIndex,
                    int? pageSize,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) =>
                    service.GetHistoryAsync(
                        openingTypeSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetOpeningTypeHistory");
    }
}
