using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonReportingLineEndpoints
{
    internal static void Map(
        RouteGroupBuilder organization,
        RouteGroupBuilder people,
        RouteGroupBuilder writes
    )
    {
        organization
            .MapGet(
                "/personnel/units/{unitId:guid}/management",
                (
                    string organizationSlug,
                    Guid unitId,
                    IPersonReportingLines service,
                    CancellationToken token
                ) => service.GetUnitManagementAsync(unitId, token)
            )
            .WithName("GetPersonnelUnitManagement")
            .ProducesProblem(403)
            .ProducesProblem(404);

        const string path = "/{personSlug}/reporting-lines";
        people
            .MapGet(
                path,
                (
                    string organizationSlug,
                    string personSlug,
                    IPersonReportingLines service,
                    CancellationToken token
                ) => service.GetAsync(personSlug, token)
            )
            .WithName("GetPersonReportingLines")
            .ProducesProblem(403);

        var changes = writes
            .MapGroup(path)
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        changes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    RecordPersonReportingLine request,
                    IPersonReportingLines service,
                    CancellationToken token
                ) => service.RecordAsync(personSlug, request, token)
            )
            .WithName("RecordPersonReportingLine");
        changes
            .MapPost(
                "/{periodId:guid}/end",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    EndPersonReportingLine request,
                    IPersonReportingLines service,
                    CancellationToken token
                ) => service.EndAsync(personSlug, periodId, request, token)
            )
            .WithName("EndPersonReportingLine");
        changes
            .MapPost(
                "/{periodId:guid}/cancel",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    CancelPersonReportingLine request,
                    IPersonReportingLines service,
                    CancellationToken token
                ) => service.CancelAsync(personSlug, periodId, request, token)
            )
            .WithName("CancelPersonReportingLine");
    }
}
