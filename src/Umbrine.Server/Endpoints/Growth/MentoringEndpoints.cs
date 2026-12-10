using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class MentoringEndpoints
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
                    IMentoringAssignments service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListGrowthMentoring");
        group
            .MapGet(
                "/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    IMentoringAssignments service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetGrowthMentoring");
        group
            .MapGet(
                "/{personSlug}/candidates",
                (
                    string organizationSlug,
                    string personSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    IMentoringAssignments service,
                    CancellationToken cancellationToken
                ) =>
                    service.CandidatesAsync(
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListGrowthMentoringCandidates");
        group
            .MapGet(
                "/{personSlug}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMentoringAssignments service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        personSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetGrowthMentoringHistory");
        group
            .MapGet(
                "/{personSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid entryId,
                    IMentoringAssignments service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(personSlug, entryId, cancellationToken)
            )
            .WithName("GetGrowthMentoringHistoryEntry");
        group
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .MapPut(
                "/{personSlug}/participants",
                (
                    string organizationSlug,
                    string personSlug,
                    ChangeRoadmapParticipant request,
                    IMentoringAssignments service,
                    CancellationToken cancellationToken
                ) => service.ChangeAsync(personSlug, request, cancellationToken)
            )
            .WithName("ChangeGrowthRoadmapParticipant");
    }
}
