using Gloaming.Tenancy.AspNetCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class InvitationEndpoints
{
    internal static void Map(RouteGroupBuilder api, RouteGroupBuilder organization)
    {
        organization
            .MapGet(
                "/invitations",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    IOrganizationInvitations invitations,
                    CancellationToken token
                ) => invitations.ListAsync(page, token)
            )
            .WithName("ListInvitations")
            .ProducesProblem(422)
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPost(
                "/invitations",
                (
                    string organizationSlug,
                    CreateInvitation request,
                    IOrganizationInvitations invitations,
                    CancellationToken token
                ) => invitations.CreateAsync(request.Email, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("CreateInvitation")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPost(
                "/invitations/{invitationId:guid}/revoke",
                async (
                    string organizationSlug,
                    Guid invitationId,
                    RevokeInvitation request,
                    IOrganizationInvitations invitations,
                    CancellationToken token
                ) =>
                {
                    await invitations.RevokeAsync(invitationId, request.ExpectedVersion, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("RevokeInvitation")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var acceptance = api.MapGroup("/invitations/{invitationToken}")
            .AllowTenantless()
            .WithTags("Invitations");
        acceptance
            .MapGet(
                "",
                (
                    string invitationToken,
                    HttpContext context,
                    IOrganizationInvitations invitations,
                    CancellationToken token
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.Headers["Referrer-Policy"] = "no-referrer";
                    return invitations.PreviewAsync(invitationToken, token);
                }
            )
            .WithName("GetInvitation");
        acceptance
            .MapPost(
                "/accept",
                (
                    string invitationToken,
                    IOrganizationInvitations invitations,
                    CancellationToken token
                ) => invitations.AcceptAsync(invitationToken, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("AcceptInvitation");
    }

    private sealed record CreateInvitation(string Email);

    private sealed record RevokeInvitation(long ExpectedVersion);
}
