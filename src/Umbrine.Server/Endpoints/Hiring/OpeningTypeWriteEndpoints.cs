using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningTypeWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateOpeningType");
        writes
            .MapPut(
                "/{openingTypeSlug}/draft",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    SaveOpeningTypeDraft request,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(openingTypeSlug, request, cancellationToken)
            )
            .WithName("SaveOpeningTypeDraft");
        writes
            .MapPost(
                "/{openingTypeSlug}/publish",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    OpeningTypeVersion request,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) =>
                    service.PublishAsync(
                        openingTypeSlug,
                        request.ExpectedVersion,
                        cancellationToken
                    )
            )
            .WithName("PublishOpeningType");
        writes
            .MapPost(
                "/{openingTypeSlug}/revise",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    OpeningTypeVersion request,
                    IOpeningTypesService service,
                    CancellationToken cancellationToken
                ) =>
                    service.ReviseAsync(openingTypeSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("ReviseOpeningType");
    }
}
