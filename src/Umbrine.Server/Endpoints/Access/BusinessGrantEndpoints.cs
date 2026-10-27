using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class BusinessGrantEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        organization
            .MapGet(
                "/permissions",
                (
                    string organizationSlug,
                    IBusinessPermissions permissions,
                    CancellationToken token
                ) => permissions.ListMineAsync(token)
            )
            .WithName("ListMyBusinessPermissions")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapGet(
                "/business-grants",
                (
                    string organizationSlug,
                    IBusinessPermissions permissions,
                    CancellationToken token
                ) => permissions.GetAdministrationAsync(token)
            )
            .WithName("GetBusinessGrantAdministration")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPut(
                "/business-grants/{userId:guid}",
                (
                    string organizationSlug,
                    Guid userId,
                    ChangeBusinessGrant request,
                    IBusinessPermissions permissions,
                    CancellationToken token
                ) => permissions.ChangeAsync(userId, request, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ChangeBusinessGrant")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
