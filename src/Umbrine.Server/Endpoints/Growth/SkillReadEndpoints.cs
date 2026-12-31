using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class SkillReadEndpoints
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
                    Guid[]? tagIds,
                    string? sort,
                    bool? descending,
                    ISkills service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        state,
                        tagIds,
                        cancellationToken,
                        sort,
                        descending ?? false
                    )
            )
            .WithName("ListGrowthSkills");
        reads
            .MapGet(
                "/{skillSlug}",
                (
                    string organizationSlug,
                    string skillSlug,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(skillSlug, cancellationToken)
            )
            .WithName("GetGrowthSkill");
        reads
            .MapGet(
                "/{skillSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string skillSlug,
                    int number,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.GetRevisionAsync(skillSlug, number, cancellationToken)
            )
            .WithName("GetGrowthSkillRevision");
        reads
            .MapGet(
                "/{skillSlug}/history",
                (
                    string organizationSlug,
                    string skillSlug,
                    int? pageIndex,
                    int? pageSize,
                    ISkills service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        skillSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetGrowthSkillHistory");
        reads
            .MapGet(
                "/{skillSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string skillSlug,
                    Guid entryId,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(skillSlug, entryId, cancellationToken)
            )
            .WithName("GetGrowthSkillHistoryEntry");
    }
}
