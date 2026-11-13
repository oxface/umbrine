using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class MyRoadmapWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateMyGrowthRoadmap");
        writes
            .MapPut(
                "",
                (
                    string organizationSlug,
                    SaveRoadmapPlan request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(request, cancellationToken)
            )
            .WithName("SaveMyGrowthRoadmap");
        writes
            .MapPost(
                "/objectives",
                (
                    string organizationSlug,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.CreateObjectiveAsync(cancellationToken)
            )
            .WithName("CreateMyGrowthObjective");
        writes
            .MapPut(
                "/objectives/{objectiveSlug}",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    SaveRoadmapObjective request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.SaveObjectiveAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("SaveMyGrowthObjective");
        writes
            .MapPost(
                "/objectives/{objectiveSlug}/start",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    GrowthVersion request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) =>
                    service.StartObjectiveAsync(
                        objectiveSlug,
                        request.ExpectedVersion,
                        cancellationToken
                    )
            )
            .WithName("StartMyGrowthObjective");
        writes
            .MapPost(
                "/objectives/{objectiveSlug}/complete",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    CompleteRoadmapObjective request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.CompleteObjectiveAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("CompleteMyGrowthObjective");
        writes
            .MapPost(
                "/objectives/{objectiveSlug}/reopen",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    GrowthVersion request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) =>
                    service.ReopenObjectiveAsync(
                        objectiveSlug,
                        request.ExpectedVersion,
                        cancellationToken
                    )
            )
            .WithName("ReopenMyGrowthObjective");
        writes
            .MapPost(
                "/objectives/{objectiveSlug}/cancel",
                (
                    string organizationSlug,
                    string objectiveSlug,
                    CancelRoadmapObjective request,
                    IMyRoadmap service,
                    CancellationToken cancellationToken
                ) => service.CancelObjectiveAsync(objectiveSlug, request, cancellationToken)
            )
            .WithName("CancelMyGrowthObjective");
    }
}
