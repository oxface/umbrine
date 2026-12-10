using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class BusinessRoleEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var roles = organization.MapGroup("/business-roles");
        roles
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateBusinessRole request,
                    IBusinessRoles service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .WithName("CreateBusinessRole");
        roles
            .MapPut(
                "/{roleSlug}",
                (
                    string organizationSlug,
                    string roleSlug,
                    UpdateBusinessRole request,
                    IBusinessRoles service,
                    CancellationToken cancellationToken
                ) => service.UpdateAsync(roleSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .WithName("UpdateBusinessRole");
        roles
            .MapPut(
                "/{roleSlug}/members/{userId:guid}",
                (
                    string organizationSlug,
                    string roleSlug,
                    Guid userId,
                    ChangeBusinessRoleMembership request,
                    IBusinessRoles service,
                    CancellationToken cancellationToken
                ) => service.ChangeMemberAsync(roleSlug, userId, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .WithName("ChangeBusinessRoleMember");
    }
}
