using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PeopleExportEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/export",
                async (
                    string organizationSlug,
                    HttpContext context,
                    IPeopleExport service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var file = await service.ExportAsync(cancellationToken);

                    context.Response.Headers.CacheControl = "no-store";
                    return Results.File(file.Content, "text/csv; charset=utf-8", file.Name);
                }
            )
            .WithName("ExportPeople")
            .Produces<Stream>(StatusCodes.Status200OK, "text/csv")
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(422)
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
