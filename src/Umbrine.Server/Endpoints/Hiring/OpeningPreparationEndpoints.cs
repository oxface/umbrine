using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningPreparationEndpoints
{
    internal static void Map(RouteGroupBuilder openings, RouteGroupBuilder writes)
    {
        openings
            .MapGet(
                "/{openingSlug}/preparation",
                (
                    string organizationSlug,
                    string openingSlug,
                    IOpeningPreparationService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(openingSlug, cancellationToken)
            )
            .WithName("GetOpeningPreparation");
        openings
            .MapGet(
                "/team-candidates",
                (
                    string organizationSlug,
                    IOpeningPreparationService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25,
                    string? search = null
                ) =>
                    service.ListPeopleAsync(
                        new PageRequest(pageIndex, pageSize),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListOpeningTeamCandidates");
        writes
            .MapPut(
                "/{openingSlug}/team",
                (
                    string organizationSlug,
                    string openingSlug,
                    SaveOpeningTeam request,
                    IOpeningPreparationService service,
                    CancellationToken cancellationToken
                ) => service.SaveTeamAsync(openingSlug, request, cancellationToken)
            )
            .WithName("SaveOpeningTeam");
        writes
            .MapPost(
                "/{openingSlug}/preparation/reviews",
                (
                    string organizationSlug,
                    string openingSlug,
                    RecordOpeningPreparationReview request,
                    IOpeningPreparationService service,
                    CancellationToken cancellationToken
                ) => service.RecordReviewAsync(openingSlug, request, cancellationToken)
            )
            .WithName("RecordOpeningPreparationReview");
    }
}
