using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningTypeEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var types = organization
            .MapGroup("/hiring/opening-types")
            .WithTags("Hiring")
            .ProducesProblem(404);
        types
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    string? state,
                    string? sort,
                    bool? descending,
                    IOpeningTypesService service,
                    CancellationToken token
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        state,
                        sort,
                        descending ?? false,
                        token
                    )
            )
            .WithName("ListOpeningTypes");
        types
            .MapGet(
                "/{openingTypeSlug}",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    IOpeningTypesService service,
                    CancellationToken token
                ) => service.GetAsync(openingTypeSlug, token)
            )
            .WithName("GetOpeningType");
        types
            .MapGet(
                "/{openingTypeSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    int number,
                    IOpeningTypesService service,
                    CancellationToken token
                ) => service.RevisionAsync(openingTypeSlug, number, token)
            )
            .WithName("GetOpeningTypeRevision");
        types
            .MapGet(
                "/{openingTypeSlug}/history",
                (
                    string organizationSlug,
                    string openingTypeSlug,
                    int? pageIndex,
                    int? pageSize,
                    IOpeningTypesService service,
                    CancellationToken token
                ) =>
                    service.HistoryAsync(
                        openingTypeSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        token
                    )
            )
            .WithName("GetOpeningTypeHistory");

        var writes = types
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "",
                (string organizationSlug, IOpeningTypesService service, CancellationToken token) =>
                    service.CreateAsync(token)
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
                    CancellationToken token
                ) => service.SaveAsync(openingTypeSlug, request, token)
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
                    CancellationToken token
                ) => service.PublishAsync(openingTypeSlug, request.ExpectedVersion, token)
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
                    CancellationToken token
                ) => service.ReviseAsync(openingTypeSlug, request.ExpectedVersion, token)
            )
            .WithName("ReviseOpeningType");
    }
}
