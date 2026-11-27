using Umbrine.Handbook;
using Umbrine.Handbook.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Handbook;

internal static class HandbookEndpoints
{
    internal static IServiceCollection AddHandbookHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<HandbookExceptionHandler>();
        return services.AddHandbookModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        var handbook = organization.MapGroup("/handbook").WithTags("Handbook").ProducesProblem(404);
        MapReaderEndpoints(handbook.MapGroup("/pages"));
        MapAuthoringEndpoints(handbook.MapGroup("/authoring/pages"));
    }

    private static void MapReaderEndpoints(RouteGroupBuilder pages)
    {
        pages
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IHandbookReader reader,
                    CancellationToken cancellationToken
                ) => reader.ListAsync(cancellationToken)
            )
            .WithName("ListPublishedHandbookPages")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        pages
            .MapGet(
                "/{pageSlug}",
                (
                    string organizationSlug,
                    string pageSlug,
                    IHandbookReader reader,
                    CancellationToken cancellationToken
                ) => reader.GetAsync(pageSlug, cancellationToken)
            )
            .WithName("GetPublishedHandbookPage")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static void MapAuthoringEndpoints(RouteGroupBuilder pages)
    {
        pages
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IHandbookAuthoring authoring,
                    CancellationToken cancellationToken
                ) => authoring.ListAsync(cancellationToken)
            )
            .WithName("GetHandbookAuthoringCatalogue")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        pages
            .MapGet(
                "/{pageSlug}",
                (
                    string organizationSlug,
                    string pageSlug,
                    IHandbookAuthoring authoring,
                    CancellationToken cancellationToken
                ) => authoring.GetAsync(pageSlug, cancellationToken)
            )
            .WithName("GetHandbookPageDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var writes = pages
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        HandbookDraftAssistantEndpoints.Map(pages, writes);
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateHandbookPage request,
                    IHandbookAuthoring authoring,
                    CancellationToken cancellationToken
                ) => authoring.CreateAsync(request, cancellationToken)
            )
            .WithName("CreateHandbookPage")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{pageSlug}",
                (
                    string organizationSlug,
                    string pageSlug,
                    SaveHandbookPageDraft request,
                    IHandbookAuthoring authoring,
                    CancellationToken cancellationToken
                ) => authoring.SaveDraftAsync(pageSlug, request, cancellationToken)
            )
            .WithName("SaveHandbookPageDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/{pageSlug}/publish",
                (
                    string organizationSlug,
                    string pageSlug,
                    PublishHandbookPage request,
                    IHandbookAuthoring authoring,
                    CancellationToken cancellationToken
                ) => authoring.PublishAsync(pageSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("PublishHandbookPage")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
