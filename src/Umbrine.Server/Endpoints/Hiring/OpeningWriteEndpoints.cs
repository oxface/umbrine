using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningWriteEndpoints
{
    internal static void Map(RouteGroupBuilder openings)
    {
        openings
            .MapPost(
                "",
                (
                    string organizationSlug,
                    IOpeningsService service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateOpening");
        openings
            .MapPut(
                "/{openingSlug}/draft",
                (
                    string organizationSlug,
                    string openingSlug,
                    SaveOpeningDraft request,
                    IOpeningsService service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(openingSlug, request, cancellationToken)
            )
            .WithName("SaveOpeningDraft");
    }
}
