using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class MyRoadmapsEndpoints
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
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyGrowthRoadmaps");
        group
            .MapGet(
                "/{roadmapId:guid}",
                (
                    string organizationSlug,
                    Guid roadmapId,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.GetRoadmapAsync(roadmapId, cancellationToken)
            )
            .WithName("GetMyGrowthRoadmapById");

        var writes = group.MapGroup("/{roadmapId:guid}").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPut(
                "",
                (
                    string organizationSlug,
                    Guid roadmapId,
                    SaveRoadmapPlan request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(roadmapId, request, cancellationToken)
            )
            .WithName("SaveMyGrowthRoadmap");
        writes
            .MapPost(
                "/close",
                (
                    string organizationSlug,
                    Guid roadmapId,
                    GrowthVersion request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.CloseAsync(roadmapId, request.ExpectedVersion, cancellationToken)
            )
            .WithName("CloseMyGrowthRoadmap");
        writes
            .MapPost(
                "/objectives",
                (
                    string organizationSlug,
                    Guid roadmapId,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.CreateObjectiveAsync(roadmapId, cancellationToken)
            )
            .WithName("CreateMyGrowthObjective");
    }
}
