using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints;

internal static class EmployeeTechnologyEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var profile = organization.MapGroup("/employee/technology-experience").WithTags("Employee");
        profile
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IMyTechnologyExperience service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(cancellationToken)
            )
            .WithName("ListMyTechnologyExperience")
            .ProducesProblem(422);

        var writes = profile
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    SaveTechnologyExperience request,
                    IMyTechnologyExperience service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .WithName("RecordTechnologyExperience");
        writes
            .MapPut(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    SaveTechnologyExperience request,
                    IMyTechnologyExperience service,
                    CancellationToken cancellationToken
                ) => service.UpdateAsync(id, request, cancellationToken)
            )
            .WithName("UpdateTechnologyExperience");
        writes
            .MapDelete(
                "/{id:guid}",
                async (
                    string organizationSlug,
                    Guid id,
                    long expectedVersion,
                    IMyTechnologyExperience service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.RemoveAsync(id, expectedVersion, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("RemoveTechnologyExperience");
    }
}
