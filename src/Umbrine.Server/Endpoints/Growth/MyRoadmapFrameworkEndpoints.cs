using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class MyRoadmapFrameworkEndpoints
{
    internal static void Map(RouteGroupBuilder framework)
    {
        framework
            .MapGet(
                "/skills/{skillSlug}/revisions",
                (
                    string organizationSlug,
                    string skillSlug,
                    IMyRoadmapFramework service,
                    CancellationToken cancellationToken
                ) => service.SkillRevisionsAsync(skillSlug, cancellationToken)
            )
            .WithName("ListMyRoadmapSkillRevisions");

        framework
            .MapGet(
                "/skills",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IMyRoadmapFramework service,
                    CancellationToken cancellationToken
                ) =>
                    service.SkillsAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListMyRoadmapSkillOptions");
        framework
            .MapGet(
                "/target-profiles",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IMyRoadmapFramework service,
                    CancellationToken cancellationToken
                ) =>
                    service.ProfilesAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListMyRoadmapProfileOptions");
        framework
            .MapGet(
                "/skills/{skillSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string skillSlug,
                    int revision,
                    IMyRoadmapFramework service,
                    CancellationToken cancellationToken
                ) => service.SkillAsync(skillSlug, revision, cancellationToken)
            )
            .WithName("GetMyRoadmapSkillRevision");
        framework
            .MapGet(
                "/target-profiles/{profileSlug}/revisions/{revision:int}",
                (
                    string organizationSlug,
                    string profileSlug,
                    int revision,
                    IMyRoadmapFramework service,
                    CancellationToken cancellationToken
                ) => service.ProfileAsync(profileSlug, revision, cancellationToken)
            )
            .WithName("GetMyRoadmapProfileRevision");
    }
}
