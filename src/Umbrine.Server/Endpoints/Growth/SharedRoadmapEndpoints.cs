using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class SharedRoadmapEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListSharedGrowthRoadmaps");
        group
            .MapGet(
                "/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetSharedGrowthRoadmap");
        group
            .MapGet(
                "/{personSlug}/roadmaps",
                (
                    string organizationSlug,
                    string personSlug,
                    int? pageIndex,
                    int? pageSize,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) =>
                    service.RoadmapsAsync(
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListAssignedGrowthRoadmaps");
        group
            .MapGet(
                "/{personSlug}/roadmaps/{roadmapId:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid roadmapId,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) => service.GetRoadmapAsync(personSlug, roadmapId, cancellationToken)
            )
            .WithName("GetAssignedGrowthRoadmapById");
        group
            .MapGet(
                "/{personSlug}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? roadmapId,
                    int? pageIndex,
                    int? pageSize,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        personSlug,
                        roadmapId,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetSharedGrowthRoadmapHistory");
        group
            .MapGet(
                "/{personSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid entryId,
                    Guid? roadmapId,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(personSlug, roadmapId, entryId, cancellationToken)
            )
            .WithName("GetSharedGrowthRoadmapHistoryEntry");
        group
            .MapGet(
                "/{personSlug}/objectives",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? roadmapId,
                    int? pageIndex,
                    int? pageSize,
                    string? skillSlug,
                    string? state,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) =>
                    service.ObjectivesAsync(
                        personSlug,
                        roadmapId,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        skillSlug,
                        MyRoadmapReadEndpoints.ParseState(state),
                        cancellationToken
                    )
            )
            .WithName("ListSharedGrowthObjectives");
        group
            .MapGet(
                "/{personSlug}/objectives/{objectiveSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) => service.GetObjectiveAsync(personSlug, objectiveSlug, cancellationToken)
            )
            .WithName("GetSharedGrowthObjective");
        group
            .MapGet(
                "/{personSlug}/objectives/{objectiveSlug}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    int? pageIndex,
                    int? pageSize,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) =>
                    service.ObjectiveHistoryAsync(
                        personSlug,
                        objectiveSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetSharedGrowthObjectiveHistory");
        group
            .MapGet(
                "/{personSlug}/objectives/{objectiveSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    string objectiveSlug,
                    Guid entryId,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) =>
                    service.ObjectiveHistoryEntryAsync(
                        personSlug,
                        objectiveSlug,
                        entryId,
                        cancellationToken
                    )
            )
            .WithName("GetSharedGrowthObjectiveHistoryEntry");
        group
            .MapGet(
                "/{personSlug}/framework/skills/{skillSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string personSlug,
                    string skillSlug,
                    int revision,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) => service.SkillAsync(personSlug, skillSlug, revision, cancellationToken)
            )
            .WithName("GetSharedRoadmapSkillRevision");
        group
            .MapGet(
                "/{personSlug}/framework/target-profiles/{profileSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string personSlug,
                    string profileSlug,
                    int revision,
                    ISharedRoadmaps service,
                    CancellationToken cancellationToken
                ) => service.ProfileAsync(personSlug, profileSlug, revision, cancellationToken)
            )
            .WithName("GetSharedRoadmapProfileRevision");
    }
}
