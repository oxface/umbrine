using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class ExperienceEndpoints
{
    internal static void Map(RouteGroupBuilder growth)
    {
        var policy = growth.MapGroup("/experience-policy");
        policy
            .MapGet(
                "",
                async (
                    string organizationSlug,
                    IExperiencePolicies service,
                    CancellationToken cancellationToken
                ) => new ExperiencePolicySettings(await service.GetAsync(cancellationToken))
            )
            .WithName("GetGrowthExperiencePolicy");
        policy
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .MapPut(
                "",
                (
                    string organizationSlug,
                    ApplyExperiencePolicy request,
                    IExperiencePolicies service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(request, cancellationToken)
            )
            .WithName("ApplyGrowthExperiencePolicy");
        MapOwnReads(growth.MapGroup("/me/experience"));
        MapSharedReads(growth.MapGroup("/shared-experience/{personSlug}"));
        var writes = growth.MapGroup("/me/experience").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateMyGrowthExperience");
        writes
            .MapPut(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    SaveExperience request,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(id, request, cancellationToken)
            )
            .WithName("SaveMyGrowthExperience");
        writes
            .MapPost(
                "/{id:guid}/archive",
                (
                    string organizationSlug,
                    Guid id,
                    GrowthVersion request,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.ArchiveAsync(id, request, cancellationToken)
            )
            .WithName("ArchiveMyGrowthExperience");
    }

    private static void MapSharedReads(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/workspace",
                (
                    string organizationSlug,
                    string personSlug,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.WorkspaceAsync(personSlug, cancellationToken)
            )
            .WithName("GetSharedGrowthExperienceWorkspace");
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    bool? archived,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        archived ?? false,
                        cancellationToken
                    )
            )
            .WithName("ListSharedGrowthExperience");
        group
            .MapGet(
                "/{id:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid id,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(id, personSlug, cancellationToken)
            )
            .WithName("GetSharedGrowthExperience");
        group
            .MapGet(
                "/{id:guid}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid id,
                    int? pageIndex,
                    int? pageSize,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        id,
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetSharedGrowthExperienceHistory");
        group
            .MapGet(
                "/{id:guid}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid id,
                    Guid entryId,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(id, personSlug, entryId, cancellationToken)
            )
            .WithName("GetSharedGrowthExperienceHistoryEntry");
    }

    private static void MapOwnReads(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/workspace",
                (
                    string organizationSlug,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.WorkspaceAsync(null, cancellationToken)
            )
            .WithName("GetMyGrowthExperienceWorkspace");
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    bool? archived,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        null,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        archived ?? false,
                        cancellationToken
                    )
            )
            .WithName("ListMyGrowthExperience");
        group
            .MapGet(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(id, null, cancellationToken)
            )
            .WithName("GetMyGrowthExperience");
        group
            .MapGet(
                "/{id:guid}/history",
                (
                    string organizationSlug,
                    Guid id,
                    int? pageIndex,
                    int? pageSize,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        id,
                        null,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetMyGrowthExperienceHistory");
        group
            .MapGet(
                "/{id:guid}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    Guid entryId,
                    IPracticalExperience service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(id, null, entryId, cancellationToken)
            )
            .WithName("GetMyGrowthExperienceHistoryEntry");
    }
}
