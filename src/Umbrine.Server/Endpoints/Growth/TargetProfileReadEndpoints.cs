using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class TargetProfileReadEndpoints
{
    internal static void Map(RouteGroupBuilder reads)
    {
        reads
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
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken,
                        state,
                        sort,
                        descending ?? false
                    )
            )
            .WithName("ListGrowthTargetProfiles");
        reads
            .MapGet(
                "/{profileSlug}",
                (
                    string organizationSlug,
                    string profileSlug,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(profileSlug, cancellationToken)
            )
            .WithName("GetGrowthTargetProfile");
        reads
            .MapGet(
                "/{profileSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string profileSlug,
                    int number,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.GetRevisionAsync(profileSlug, number, cancellationToken)
            )
            .WithName("GetGrowthTargetProfileRevision");
        reads
            .MapGet(
                "/{profileSlug}/history",
                (
                    string organizationSlug,
                    string profileSlug,
                    int? pageIndex,
                    int? pageSize,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        profileSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetGrowthTargetProfileHistory");
        reads
            .MapGet(
                "/{profileSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string profileSlug,
                    Guid entryId,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(profileSlug, entryId, cancellationToken)
            )
            .WithName("GetGrowthTargetProfileHistoryEntry");
    }
}
