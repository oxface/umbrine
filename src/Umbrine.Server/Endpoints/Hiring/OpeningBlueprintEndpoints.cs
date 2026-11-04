using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningBlueprintEndpoints
{
    internal static void Map(RouteGroupBuilder openings, RouteGroupBuilder writes)
    {
        openings
            .MapGet(
                "/{openingSlug}/blueprint",
                (
                    string organizationSlug,
                    string openingSlug,
                    IOpeningBlueprintService service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(openingSlug, cancellationToken)
            )
            .WithName("GetOpeningBlueprint");
        writes
            .MapPut(
                "/{openingSlug}/blueprint",
                (
                    string organizationSlug,
                    string openingSlug,
                    SaveOpeningBlueprint request,
                    IOpeningBlueprintService service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(openingSlug, request, cancellationToken)
            )
            .WithName("SaveOpeningBlueprint");
        openings
            .MapGet(
                "/{openingSlug}/blueprint/history",
                (
                    string organizationSlug,
                    string openingSlug,
                    [AsParameters] PageRequest page,
                    IOpeningBlueprintService service,
                    CancellationToken cancellationToken
                ) => service.GetHistoryAsync(openingSlug, page, cancellationToken)
            )
            .WithName("GetOpeningBlueprintHistory");
        OpeningBlueprintConversationEndpoints.Map(openings, writes);
    }
}
