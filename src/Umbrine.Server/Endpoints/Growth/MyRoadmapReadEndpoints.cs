using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class MyRoadmapReadEndpoints
{
    internal static void Map(RouteGroupBuilder reads)
    {
        reads
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetMyGrowthRoadmap");
        reads
            .MapGet(
                "/history",
                (
                    string organizationSlug,
                    Guid? roadmapId,
                    int? pageIndex,
                    int? pageSize,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        roadmapId,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetMyGrowthRoadmapHistory");
        reads
            .MapGet(
                "/history/{entryId:guid}",
                (
                    string organizationSlug,
                    Guid entryId,
                    Guid? roadmapId,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(roadmapId, entryId, cancellationToken)
            )
            .WithName("GetMyGrowthRoadmapHistoryEntry");
        reads
            .MapGet(
                "/objectives",
                (
                    string organizationSlug,
                    Guid? roadmapId,
                    int? pageIndex,
                    int? pageSize,
                    string? skillSlug,
                    string? state,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) =>
                    service.ObjectivesAsync(
                        roadmapId,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        skillSlug,
                        ParseState(state),
                        cancellationToken
                    )
            )
            .WithName("ListMyGrowthObjectives");
        reads
            .MapGet(
                "/objectives/{objectiveSlug}",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.GetObjectiveAsync(objectiveSlug, cancellationToken)
            )
            .WithName("GetMyGrowthObjective");
        reads
            .MapGet(
                "/objectives/{objectiveSlug}/history",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) =>
                    service.ObjectiveHistoryAsync(
                        objectiveSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetMyGrowthObjectiveHistory");
        reads
            .MapGet(
                "/objectives/{objectiveSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    Guid entryId,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.ObjectiveHistoryEntryAsync(objectiveSlug, entryId, cancellationToken)
            )
            .WithName("GetMyGrowthObjectiveHistoryEntry");
    }

    internal static RoadmapObjectiveState? ParseState(string? value) =>
        value switch
        {
            null or "" => null,
            "planned" => RoadmapObjectiveState.Planned,
            "in-progress" => RoadmapObjectiveState.InProgress,
            "self-completed" => RoadmapObjectiveState.SelfCompleted,
            "cancelled" => RoadmapObjectiveState.Cancelled,
            "accepted" => RoadmapObjectiveState.Accepted,
            _ => throw new GrowthValidationException("collection.state.invalid"),
        };
}
