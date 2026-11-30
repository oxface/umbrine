using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonEmploymentEndpoints
{
    internal static void Map(RouteGroupBuilder people, RouteGroupBuilder writes)
    {
        const string path = "/{personSlug}/employment";
        people
            .MapGet(
                path,
                (
                    string organizationSlug,
                    string personSlug,
                    IPersonEmployment service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetPersonEmployment")
            .ProducesProblem(403);
        writes
            .MapPost(
                path + "/existing",
                (
                    string organizationSlug,
                    string personSlug,
                    RecordExistingEmployment request,
                    IPersonEmployment service,
                    CancellationToken cancellationToken
                ) => service.RecordExistingAsync(personSlug, request, cancellationToken)
            )
            .WithName("RecordExistingEmployment")
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                path + "/{periodId:guid}/end",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    RecordEmploymentEnd request,
                    IPersonEmployment service,
                    CancellationToken cancellationToken
                ) => service.RecordEndAsync(personSlug, periodId, request, cancellationToken)
            )
            .WithName("RecordEmploymentEnd")
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }
}
